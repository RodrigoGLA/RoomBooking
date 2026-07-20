using RoomBooking.Domain.Common;

namespace RoomBooking.Domain.Entities;

public sealed class Room
{
    public string Id { get; private set; } = default!;
    public int Capacity { get; private set; }

    private Room()
    {
    }

    public Room(string id, int capacity)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new DomainException("Room id is required.");

        if (capacity <= 0)
            throw new DomainException("Room capacity must be greater than zero.");

        Id = id;
        Capacity = capacity;
    }
}
