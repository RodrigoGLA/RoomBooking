using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Abstractions;

public interface IRoomRepository
{
    Task<Room?> GetByIdAsync(string id, CancellationToken ct);
    Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken ct);
}
