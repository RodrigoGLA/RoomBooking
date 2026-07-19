using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Enums;

namespace RoomBooking.Infrastructure.Persistence.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly ApplicationDbContext _context;

    public AppointmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Appointment appointment, CancellationToken ct) =>
        await _context.Appointments.AddAsync(appointment, ct);

    public Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _context.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Appointment>> GetActiveByRoomAndRangeAsync(string roomId, DateTime start, DateTime end, CancellationToken ct) =>
        await _context.Appointments
            .Where(a => a.RoomId == roomId
                     && a.Status == AppointmentStatus.Confirmed
                     && a.Range.Start < end
                     && start < a.Range.End)
            .OrderBy(a => a.Range.Start)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Appointment>> GetActiveByUserAsync(Guid userId, CancellationToken ct) =>
        await _context.Appointments
            .Where(a => a.UserId == userId && a.Status == AppointmentStatus.Confirmed)
            .OrderBy(a => a.Range.Start)
            .ToListAsync(ct);

    public Task<bool> HasOverlapAsync(string roomId, DateTime start, DateTime end, CancellationToken ct) =>
        _context.Appointments.AnyAsync(a =>
            a.RoomId == roomId
            && a.Status == AppointmentStatus.Confirmed
            && a.Range.Start < end
            && start < a.Range.End, ct);

    public Task SaveChangesAsync(CancellationToken ct) =>
        _context.SaveChangesAsync(ct);
}
