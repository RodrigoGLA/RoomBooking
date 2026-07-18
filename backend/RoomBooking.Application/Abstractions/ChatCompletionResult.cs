namespace RoomBooking.Application.Abstractions;

public record ChatCompletionResult(string? Content, IReadOnlyList<ToolCallRequest>? ToolCalls);
