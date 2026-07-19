using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Abstractions;

public interface IAppointmentRepository
{
    Task AddAsync(Appointment appointment, CancellationToken ct);
    Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Appointment>> GetActiveByRoomAndRangeAsync(string roomId, DateTime start, DateTime end, CancellationToken ct);
    Task<IReadOnlyList<Appointment>> GetActiveByUserAsync(Guid userId, CancellationToken ct);
    Task<bool> HasOverlapAsync(string roomId, DateTime start, DateTime end, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
