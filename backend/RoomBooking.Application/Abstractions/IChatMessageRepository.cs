using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Abstractions;

public interface IChatMessageRepository
{
    Task<IReadOnlyList<ChatMessage>> GetRecentByUserAsync(Guid userId, int count, CancellationToken ct);
    Task AddAsync(ChatMessage message, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
