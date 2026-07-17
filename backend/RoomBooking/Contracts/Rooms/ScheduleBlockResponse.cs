namespace RoomBooking.Contracts.Rooms;

public record ScheduleBlockResponse(DateTime Start, DateTime End, string Status);
