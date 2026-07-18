namespace RoomBooking.Application.Chat;

public record ChatMessageResult(Guid Id, string Role, string Content, DateTime CreatedAtUtc);
