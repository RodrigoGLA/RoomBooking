namespace RoomBooking.Application.Rooms;

public record ScheduleBlock(DateTime Start, DateTime End, ScheduleBlockStatus Status);
