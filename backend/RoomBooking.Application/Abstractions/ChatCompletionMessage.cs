namespace RoomBooking.Application.Abstractions;

public record ChatCompletionMessage(
    string Role,
    string? Content,
    IReadOnlyList<ToolCallRequest>? ToolCalls = null,
    string? ToolCallId = null);
