using RoomBooking.Domain.Common;
using RoomBooking.Domain.Enums;

namespace RoomBooking.Domain.Entities;

public sealed class ChatMessage
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public ChatMessageRole Role { get; private set; }
    public string Content { get; private set; } = default!;
    public DateTime CreatedAtUtc { get; private set; }

    private ChatMessage()
    {
    }

    public static ChatMessage Create(Guid userId, ChatMessageRole role, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new DomainException("Chat message content is required.");

        return new ChatMessage
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Role = role,
            Content = content,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}
