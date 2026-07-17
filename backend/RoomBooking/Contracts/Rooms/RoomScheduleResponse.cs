namespace RoomBooking.Contracts.Rooms;

public record RoomScheduleResponse(string RoomId, DateTime Start, DateTime End, IReadOnlyList<ScheduleBlockResponse> Blocks);
