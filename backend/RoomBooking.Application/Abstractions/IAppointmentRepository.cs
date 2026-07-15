using RoomBooking.Domain.Entities;
using RoomBooking.Domain.ValueObjects;

namespace RoomBooking.Application.Abstractions;

public interface IAppointmentRepository
{
    Task AddAsync(Appointment appointment, CancellationToken ct);
    Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Appointment>> GetActiveByRoomAndRangeAsync(string roomId, TimeRange range, CancellationToken ct);
    Task<bool> HasOverlapAsync(string roomId, TimeRange range, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
