using RoomBooking.Domain.Common;

namespace RoomBooking.Domain.ValueObjects;

public sealed record TimeRange
{
    private static readonly TimeSpan SlotSize = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(3);

    public DateTime Start { get; }
    public DateTime End { get; }

    private TimeRange(DateTime start, DateTime end)
    {
        Start = start;
        End = end;
    }

    public static TimeRange Create(DateTime start, DateTime end)
    {
        if (start.Kind != DateTimeKind.Utc || end.Kind != DateTimeKind.Utc)
            throw new DomainException("Start and End must be expressed in UTC.");

        if (start >= end)
            throw new DomainException("Start must be earlier than End.");

        if (!IsAlignedToSlot(start) || !IsAlignedToSlot(end))
            throw new DomainException("Start and End must align to 30-minute slots.");

        if (end - start > MaxDuration)
            throw new DomainException("An appointment cannot exceed 3 hours.");

        return new TimeRange(start, end);
    }

    public bool OverlapsWith(TimeRange other) => Start < other.End && other.Start < End;

    private static bool IsAlignedToSlot(DateTime value) =>
        value.Millisecond == 0 && value.Second == 0 && value.Minute % (int)SlotSize.TotalMinutes == 0;
}
