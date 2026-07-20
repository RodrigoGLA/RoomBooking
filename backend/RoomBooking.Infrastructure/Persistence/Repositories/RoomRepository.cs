using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Infrastructure.Persistence.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly ApplicationDbContext _context;

    public RoomRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Room?> GetByIdAsync(string id, CancellationToken ct) =>
        _context.Rooms.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken ct) =>
        await _context.Rooms.OrderBy(r => r.Id).ToListAsync(ct);
}
