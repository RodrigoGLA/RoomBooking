namespace RoomBooking.Contracts.Chat;

public record ChatMessageResponse(Guid Id, string Role, string Content, DateTime CreatedAtUtc);
