namespace RoomBooking.Application.Rooms;

public record GetRoomScheduleResult(string RoomId, DateTime Start, DateTime End, IReadOnlyList<ScheduleBlock> Blocks);
