using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Infrastructure.Persistence.Repositories;

public class ChatMessageRepository : IChatMessageRepository
{
    private readonly ApplicationDbContext _context;

    public ChatMessageRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ChatMessage>> GetRecentByUserAsync(Guid userId, int count, CancellationToken ct)
    {
        var recent = await _context.ChatMessages
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAtUtc)
            .ThenByDescending(m => m.Role)
            .Take(count)
            .ToListAsync(ct);

        recent.Reverse();

        return recent;
    }

    public async Task AddAsync(ChatMessage message, CancellationToken ct) =>
        await _context.ChatMessages.AddAsync(message, ct);

    public Task SaveChangesAsync(CancellationToken ct) =>
        _context.SaveChangesAsync(ct);
}
