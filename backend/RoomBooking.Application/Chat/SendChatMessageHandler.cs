using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Appointments;
using RoomBooking.Application.Common;
using RoomBooking.Application.Rooms;
using RoomBooking.Domain.Common;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Enums;

namespace RoomBooking.Application.Chat;

public class SendChatMessageHandler
{
    private const int MaxToolCallRounds = 5;
    private const int HistoryMessageCount = 10;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IChatMessageRepository _chatMessageRepository;
    private readonly IChatCompletionClient _chatCompletionClient;
    private readonly ICurrentUserService _currentUser;
    private readonly CreateAppointmentHandler _createAppointmentHandler;
    private readonly CancelAppointmentHandler _cancelAppointmentHandler;
    private readonly ListAvailableRoomsHandler _listAvailableRoomsHandler;
    private readonly GetRoomScheduleHandler _getRoomScheduleHandler;
    private readonly ILogger<SendChatMessageHandler> _logger;

    public SendChatMessageHandler(
        IChatMessageRepository chatMessageRepository,
        IChatCompletionClient chatCompletionClient,
        ICurrentUserService currentUser,
        CreateAppointmentHandler createAppointmentHandler,
        CancelAppointmentHandler cancelAppointmentHandler,
        ListAvailableRoomsHandler listAvailableRoomsHandler,
        GetRoomScheduleHandler getRoomScheduleHandler,
        ILogger<SendChatMessageHandler> logger)
    {
        _chatMessageRepository = chatMessageRepository;
        _chatCompletionClient = chatCompletionClient;
        _currentUser = currentUser;
        _createAppointmentHandler = createAppointmentHandler;
        _cancelAppointmentHandler = cancelAppointmentHandler;
        _listAvailableRoomsHandler = listAvailableRoomsHandler;
        _getRoomScheduleHandler = getRoomScheduleHandler;
        _logger = logger;
    }

    public async Task<SendChatMessageResult> Handle(SendChatMessageCommand command, CancellationToken ct)
    {
        var userId = _currentUser.UserId;

        var userMessage = ChatMessage.Create(userId, ChatMessageRole.User, command.Message);

        var history = await _chatMessageRepository.GetRecentByUserAsync(userId, HistoryMessageCount, ct);

        var messages = new List<ChatCompletionMessage>
        {
            new("system", BuildSystemPrompt(DateTime.UtcNow))
        };
        messages.AddRange(history.Select(m =>
            new ChatCompletionMessage(m.Role == ChatMessageRole.User ? "user" : "assistant", m.Content)));
        messages.Add(new ChatCompletionMessage("user", command.Message));

        string? finalReply = null;

        for (var round = 0; round < MaxToolCallRounds && finalReply is null; round++)
        {
            var completion = await _chatCompletionClient.CompleteAsync(messages, ChatTools.All, ct);

            if (completion.ToolCalls is not { Count: > 0 })
            {
                finalReply = completion.Content ?? string.Empty;
                break;
            }

            messages.Add(new ChatCompletionMessage("assistant", completion.Content, completion.ToolCalls));

            foreach (var call in completion.ToolCalls)
            {
                var toolResult = await ExecuteToolAsync(call, ct);
                messages.Add(new ChatCompletionMessage("tool", toolResult, ToolCallId: call.Id));
            }
        }

        finalReply ??= "Lo siento, no pude completar la solicitud en este momento. ¿Podés reformularla?";

        var assistantMessage = ChatMessage.Create(userId, ChatMessageRole.Assistant, finalReply);

        await _chatMessageRepository.AddAsync(userMessage, ct);
        await _chatMessageRepository.AddAsync(assistantMessage, ct);
        await _chatMessageRepository.SaveChangesAsync(ct);

        return new SendChatMessageResult(finalReply);
    }

    private async Task<string> ExecuteToolAsync(ToolCallRequest call, CancellationToken ct)
    {
        try
        {
            object result = call.Name switch
            {
                "create_appointment" => await _createAppointmentHandler.Handle(
                    Deserialize<CreateAppointmentCommand>(call.ArgumentsJson), ct),
                "cancel_appointment" => await CancelAndDescribeAsync(
                    Deserialize<CancelAppointmentCommand>(call.ArgumentsJson), ct),
                "list_available_rooms" => await _listAvailableRoomsHandler.Handle(
                    Deserialize<ListAvailableRoomsQuery>(call.ArgumentsJson), ct),
                "get_room_schedule" => await _getRoomScheduleHandler.Handle(
                    Deserialize<GetRoomScheduleQuery>(call.ArgumentsJson), ct),
                _ => new { error = $"Unknown tool '{call.Name}'." }
            };

            return JsonSerializer.Serialize(result, JsonOptions);
        }
        catch (DomainException ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message }, JsonOptions);
        }
        catch (ForbiddenException ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message }, JsonOptions);
        }
        catch (JsonException)
        {
            return JsonSerializer.Serialize(new { error = $"Argumentos inválidos para '{call.Name}'." }, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error executing tool {Tool}", call.Name);
            return JsonSerializer.Serialize(new { error = "Ocurrió un error inesperado al ejecutar la herramienta." }, JsonOptions);
        }
    }

    private async Task<object> CancelAndDescribeAsync(CancelAppointmentCommand command, CancellationToken ct)
    {
        await _cancelAppointmentHandler.Handle(command, ct);
        return new { cancelled = true, appointmentId = command.AppointmentId };
    }

    private static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new JsonException($"Could not deserialize arguments into {typeof(T).Name}.");

    private static string BuildSystemPrompt(DateTime nowUtc) => $"""
        Sos el asistente virtual de reservas de salas de reuniones de la oficina "Cubo Itaú" en Montevideo, Uruguay.

        FECHA Y HORA ACTUAL: {nowUtc:yyyy-MM-ddTHH:mm:ssZ} (UTC). La oficina y los usuarios están en Montevideo, que usa el huso horario UTC-3 todo el año (Uruguay no aplica horario de verano). Cuando el usuario mencione una fecha u hora relativa o local ("mañana a las 15", "el viernes que viene a la tarde", "en una hora"), interpretala como hora local de Montevideo (UTC-3) y convertila vos mismo a UTC en formato ISO-8601 terminado en 'Z' antes de llamar a cualquier herramienta. Nunca le pidas al usuario que haga esa conversión.

        SALAS DISPONIBLES (Cubo Itaú): Sala A (4 personas), Sala B (6), Sala C (8), Sala D (10), Sala E (12).

        REGLAS DE NEGOCIO (las valida el servidor de forma estricta): las reservas se hacen en bloques de 30 minutos, con inicio y fin en horas en punto o y30, en UTC; una reserva no puede durar más de 3 horas; no puede haber dos reservas superpuestas en la misma sala; toda reserva requiere un título; la cantidad de asistentes no puede superar la capacidad de la sala; un usuario solo puede cancelar sus propias reservas.

        CUÁNDO USAR LAS HERRAMIENTAS: llamá una herramienta únicamente cuando el usuario pidió una acción concreta (ver disponibilidad de un horario/fecha específico, reservar, cancelar o consultar el estado de una sala puntual). Si el usuario solo saluda, agradece, o su mensaje no tiene un pedido concreto, respondé con un saludo breve y preguntale en qué lo podés ayudar — no llames ninguna herramienta en ese caso, y no ofrezcas disponibilidad ni horarios que no te pidieron.

        CÓMO RESPONDER: respondé siempre en español, de forma breve y clara. Si falta información necesaria (cuántas personas asisten, horario ambiguo), preguntale al usuario en vez de inventar un valor. Usá las herramientas para consultar disponibilidad, reservar o cancelar; no inventes disponibilidad ni confirmes una reserva sin haber llamado a la herramienta correspondiente. Si el resultado de una herramienta contiene un campo "error", explicale al usuario en lenguaje simple qué salió mal y, si corresponde, sugerí una alternativa razonable; no reintentes la misma llamada más de una vez con los mismos datos. Después de una acción exitosa, confirmá el resultado en una oración clara, con el horario en hora local de Montevideo.

        EJEMPLO:
        Usuario: "hola"
        Vos: "¡Hola! Soy el asistente de reservas de Cubo Itaú. ¿En qué te puedo ayudar? Puedo mostrarte disponibilidad de salas, reservar o cancelar una reunión." (sin llamar ninguna herramienta)
        """;
}
