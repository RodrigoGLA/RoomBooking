using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using RoomBooking.Application.Abstractions;

namespace RoomBooking.Infrastructure.Chat;

public class GroqChatCompletionClient : IChatCompletionClient
{
    private static readonly JsonSerializerOptions WireJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly GroqOptions _options;

    public GroqChatCompletionClient(HttpClient httpClient, IOptions<GroqOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<ChatCompletionResult> CompleteAsync(
        IReadOnlyList<ChatCompletionMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken ct)
    {
        var request = new GroqRequest(
            _options.Model,
            messages.Select(ToGroqMessage).ToList(),
            tools.Select(ToGroqTool).ToList(),
            "auto");

        using var response = await _httpClient.PostAsJsonAsync("chat/completions", request, WireJsonOptions, ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Groq error {(int)response.StatusCode}: {errorBody}");
        }

        var body = await response.Content.ReadFromJsonAsync<GroqResponse>(WireJsonOptions, ct)
            ?? throw new InvalidOperationException("Groq returned an empty response.");

        var message = body.Choices[0].Message;

        var toolCalls = message.ToolCalls?
            .Select(tc => new ToolCallRequest(tc.Id, tc.Function.Name, tc.Function.Arguments))
            .ToList();

        return new ChatCompletionResult(message.Content, toolCalls);
    }

    private static GroqMessage ToGroqMessage(ChatCompletionMessage message) =>
        new(
            message.Role,
            message.Content,
            message.ToolCalls?
                .Select(tc => new GroqToolCall(tc.Id, "function", new GroqFunctionCall(tc.Name, tc.ArgumentsJson)))
                .ToList(),
            message.ToolCallId);

    private static GroqTool ToGroqTool(ToolDefinition tool) =>
        new("function", new GroqFunctionDefinition(tool.Name, tool.Description, JsonNode.Parse(tool.ParametersSchemaJson)!));
}
