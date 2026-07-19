using RoomBooking.Application.Abstractions;

namespace RoomBooking.Application.Chat;

public static class ChatTools
{
    public static readonly IReadOnlyList<ToolDefinition> All = new List<ToolDefinition>
    {
        new(
            "list_available_rooms",
            "Lista las salas que tienen al menos un hueco libre en el rango de tiempo pedido. Llamar solo si el usuario pidió explícitamente ver disponibilidad para una fecha/horario concreto; no usar como respuesta a un saludo o a un mensaje sin pedido concreto.",
            """
            {
              "type": "object",
              "properties": {
                "start": { "type": "string", "format": "date-time", "description": "Inicio del rango, UTC, ISO-8601 terminado en 'Z'." },
                "end": { "type": "string", "format": "date-time", "description": "Fin del rango, UTC, ISO-8601 terminado en 'Z'." }
              },
              "required": ["start", "end"]
            }
            """),
        new(
            "get_room_schedule",
            "Devuelve la linea de tiempo completa (bloques Available/Occupied) de una sala puntual en un rango de tiempo.",
            """
            {
              "type": "object",
              "properties": {
                "roomId": { "type": "string", "description": "Id de la sala, una letra entre 'A' y 'E'." },
                "start": { "type": "string", "format": "date-time", "description": "Inicio del rango, UTC, ISO-8601 terminado en 'Z'." },
                "end": { "type": "string", "format": "date-time", "description": "Fin del rango, UTC, ISO-8601 terminado en 'Z'." }
              },
              "required": ["roomId", "start", "end"]
            }
            """),
        new(
            "create_appointment",
            "Crea una reserva en una sala para el usuario logueado. El servidor valida solapamiento, capacidad, duracion maxima (3hs) y alineacion a slots de 30 minutos.",
            """
            {
              "type": "object",
              "properties": {
                "roomId": { "type": "string", "description": "Id de la sala, una letra entre 'A' y 'E'." },
                "title": { "type": "string", "description": "Titulo de la reunion, obligatorio." },
                "start": { "type": "string", "format": "date-time", "description": "Inicio de la reserva, UTC, ISO-8601 terminado en 'Z'." },
                "end": { "type": "string", "format": "date-time", "description": "Fin de la reserva, UTC, ISO-8601 terminado en 'Z'." },
                "attendeeCount": { "type": "integer", "description": "Cantidad de asistentes, debe ser mayor a 0 y no superar la capacidad de la sala." }
              },
              "required": ["roomId", "title", "start", "end", "attendeeCount"]
            }
            """),
        new(
            "cancel_appointment",
            "Cancela una reserva existente. Solo el usuario que la creo puede cancelarla.",
            """
            {
              "type": "object",
              "properties": {
                "appointmentId": { "type": "string", "format": "uuid", "description": "Id (GUID) de la reserva a cancelar." }
              },
              "required": ["appointmentId"]
            }
            """)
    };
}
