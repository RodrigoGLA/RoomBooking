using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.Rooms;
using RoomBooking.Contracts.Rooms;

namespace RoomBooking.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController : ControllerBase
{
    private readonly ListAvailableRoomsHandler _listAvailableRoomsHandler;
    private readonly GetRoomScheduleHandler _getRoomScheduleHandler;

    public RoomsController(
        ListAvailableRoomsHandler listAvailableRoomsHandler,
        GetRoomScheduleHandler getRoomScheduleHandler)
    {
        _listAvailableRoomsHandler = listAvailableRoomsHandler;
        _getRoomScheduleHandler = getRoomScheduleHandler;
    }

    [HttpGet("available")]
    public async Task<IActionResult> ListAvailable([FromQuery] ListAvailableRoomsRequest request, CancellationToken ct)
    {
        var query = new ListAvailableRoomsQuery(request.Start!.Value, request.End!.Value);
        var rooms = await _listAvailableRoomsHandler.Handle(query, ct);

        var response = rooms
            .Select(r => new AvailableRoomResponse(r.RoomId, r.Capacity))
            .ToList();

        return Ok(response);
    }

    [HttpGet("{roomId}/schedule")]
    public async Task<IActionResult> GetSchedule(string roomId, [FromQuery] GetRoomScheduleRequest request, CancellationToken ct)
    {
        var query = new GetRoomScheduleQuery(roomId, request.Start!.Value, request.End!.Value);
        var result = await _getRoomScheduleHandler.Handle(query, ct);

        var response = new RoomScheduleResponse(
            result.RoomId,
            result.Start,
            result.End,
            result.Blocks.Select(b => new ScheduleBlockResponse(b.Start, b.End, b.Status.ToString())).ToList());

        return Ok(response);
    }
}
