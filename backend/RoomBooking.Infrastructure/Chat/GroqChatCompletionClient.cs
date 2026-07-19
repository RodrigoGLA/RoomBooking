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

    // A stalled/cold connection can eat the whole HttpClient.Timeout (30s) before failing, so this
    // budget stays tight: one retry caps the worst case at ~2x the timeout instead of risking a long
    // hang for what is normally a one-off hiccup.
    private const int MaxNetworkAttempts = 2;

    // A tool_use_failed re-sample is cheap (fails in under a second), so we can afford more tries to
    // shrink the odds of two bad samples in a row without meaningfully hurting latency.
    private const int MaxToolUseAttempts = 3;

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

        var networkAttempt = 1;
        var toolUseAttempt = 1;

        while (true)
        {
            HttpResponseMessage response;
            try
            {
                response = await _httpClient.PostAsJsonAsync("chat/completions", request, WireJsonOptions, ct);
            }
            catch (Exception ex) when (networkAttempt < MaxNetworkAttempts
                && ex is TaskCanceledException or HttpRequestException
                && !ct.IsCancellationRequested)
            {
                networkAttempt++;
                continue;
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadFromJsonAsync<GroqResponse>(WireJsonOptions, ct)
                        ?? throw new InvalidOperationException("Groq returned an empty response.");

                    var message = body.Choices[0].Message;

                    var toolCalls = message.ToolCalls?
                        .Select(tc => new ToolCallRequest(tc.Id, tc.Function.Name, tc.Function.Arguments))
                        .ToList();

                    return new ChatCompletionResult(message.Content, toolCalls);
                }

                var errorBody = await response.Content.ReadAsStringAsync(ct);

                // Llama models served through Groq occasionally emit a malformed function call as
                // plain text instead of a structured tool call; Groq rejects that with 400
                // tool_use_failed. Re-sampling the same prompt is usually enough to self-correct.
                if (toolUseAttempt < MaxToolUseAttempts && IsRetryableToolUseFailure(errorBody))
                {
                    toolUseAttempt++;
                    continue;
                }

                throw new InvalidOperationException($"Groq error {(int)response.StatusCode}: {errorBody}");
            }
        }
    }

    private static bool IsRetryableToolUseFailure(string errorBody)
    {
        try
        {
            using var doc = JsonDocument.Parse(errorBody);
            return doc.RootElement.TryGetProperty("error", out var error)
                && error.TryGetProperty("code", out var code)
                && code.GetString() == "tool_use_failed";
        }
        catch (JsonException)
        {
            return false;
        }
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
