using RoomBooking.Domain.Common;
using RoomBooking.Domain.Enums;
using RoomBooking.Domain.ValueObjects;

namespace RoomBooking.Domain.Entities;

public sealed class Appointment
{
    public Guid Id { get; private set; }
    public string RoomId { get; private set; } = default!;
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = default!;
    public TimeRange Range { get; private set; } = default!;
    public int AttendeeCount { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Appointment()
    {
    }

    public static Appointment Create(Guid userId, Room room, string title, TimeRange range, int attendeeCount)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");

        if (attendeeCount <= 0)
            throw new DomainException("Attendee count must be greater than zero.");

        if (attendeeCount > room.Capacity)
            throw new DomainException($"Room {room.Id} capacity is {room.Capacity}; {attendeeCount} attendees requested.");

        return new Appointment
        {
            Id = Guid.NewGuid(),
            RoomId = room.Id,
            UserId = userId,
            Title = title,
            Range = range,
            AttendeeCount = attendeeCount,
            Status = AppointmentStatus.Confirmed,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Cancel()
    {
        if (Status == AppointmentStatus.Cancelled)
            throw new DomainException("Appointment is already cancelled.");

        Status = AppointmentStatus.Cancelled;
    }
}
