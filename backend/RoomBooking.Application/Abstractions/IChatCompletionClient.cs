namespace RoomBooking.Application.Abstractions;

public interface IChatCompletionClient
{
    Task<ChatCompletionResult> CompleteAsync(
        IReadOnlyList<ChatCompletionMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken ct);
}
