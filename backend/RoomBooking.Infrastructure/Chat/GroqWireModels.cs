using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace RoomBooking.Infrastructure.Chat;

internal record GroqRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("messages")] List<GroqMessage> Messages,
    [property: JsonPropertyName("tools")] List<GroqTool>? Tools,
    [property: JsonPropertyName("tool_choice")] string? ToolChoice);

internal record GroqMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string? Content,
    [property: JsonPropertyName("tool_calls")] List<GroqToolCall>? ToolCalls = null,
    [property: JsonPropertyName("tool_call_id")] string? ToolCallId = null);

internal record GroqToolCall(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] GroqFunctionCall Function);

internal record GroqFunctionCall(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("arguments")] string Arguments);

internal record GroqTool(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] GroqFunctionDefinition Function);

internal record GroqFunctionDefinition(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("parameters")] JsonNode Parameters);

internal record GroqResponse(
    [property: JsonPropertyName("choices")] List<GroqChoice> Choices);

internal record GroqChoice(
    [property: JsonPropertyName("message")] GroqResponseMessage Message,
    [property: JsonPropertyName("finish_reason")] string FinishReason);

internal record GroqResponseMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string? Content,
    [property: JsonPropertyName("tool_calls")] List<GroqToolCall>? ToolCalls);
