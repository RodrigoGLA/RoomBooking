using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Rooms;

/// <summary>
/// Given a time window and a room's confirmed appointments (already sorted by start time
/// and non-overlapping, per the booking invariants), computes the Available/Occupied
/// blocks covering the whole window.
/// </summary>
public static class RoomScheduleCalculator
{
    public static IReadOnlyList<ScheduleBlock> ComputeBlocks(
        DateTime windowStart,
        DateTime windowEnd,
        IReadOnlyList<Appointment> confirmedAppointments)
    {
        var blocks = new List<ScheduleBlock>();
        var cursor = windowStart;

        foreach (var appointment in confirmedAppointments)
        {
            var occupiedStart = appointment.Range.Start < windowStart ? windowStart : appointment.Range.Start;
            var occupiedEnd = appointment.Range.End > windowEnd ? windowEnd : appointment.Range.End;

            if (occupiedStart >= occupiedEnd)
                continue;

            if (cursor < occupiedStart)
                blocks.Add(new ScheduleBlock(cursor, occupiedStart, ScheduleBlockStatus.Available));

            blocks.Add(new ScheduleBlock(occupiedStart, occupiedEnd, ScheduleBlockStatus.Occupied));
            cursor = occupiedEnd;
        }

        if (cursor < windowEnd)
            blocks.Add(new ScheduleBlock(cursor, windowEnd, ScheduleBlockStatus.Available));

        return blocks;
    }
}
