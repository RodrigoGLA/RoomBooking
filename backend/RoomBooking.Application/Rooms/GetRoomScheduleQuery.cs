namespace RoomBooking.Application.Rooms;

public record GetRoomScheduleQuery(string RoomId, DateTime Start, DateTime End);
