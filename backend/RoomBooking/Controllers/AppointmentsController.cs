using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.Appointments;
using RoomBooking.Contracts.Appointments;

namespace RoomBooking.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly CreateAppointmentHandler _createAppointmentHandler;
    private readonly CancelAppointmentHandler _cancelAppointmentHandler;
    private readonly GetMyAppointmentsHandler _getMyAppointmentsHandler;

    public AppointmentsController(
        CreateAppointmentHandler createAppointmentHandler,
        CancelAppointmentHandler cancelAppointmentHandler,
        GetMyAppointmentsHandler getMyAppointmentsHandler)
    {
        _createAppointmentHandler = createAppointmentHandler;
        _cancelAppointmentHandler = cancelAppointmentHandler;
        _getMyAppointmentsHandler = getMyAppointmentsHandler;
    }

    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var results = await _getMyAppointmentsHandler.Handle(ct);

        var response = results.Select(r => new AppointmentResponse(
            r.Id, r.RoomId, r.Start, r.End, r.Title, r.AttendeeCount, r.Status.ToString()));

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateAppointmentRequest request, CancellationToken ct)
    {
        var command = new CreateAppointmentCommand(
            request.RoomId,
            request.Title,
            request.Start,
            request.End,
            request.AttendeeCount);

        var result = await _createAppointmentHandler.Handle(command, ct);

        var response = new AppointmentResponse(
            result.Id,
            result.RoomId,
            result.Start,
            result.End,
            result.Title,
            result.AttendeeCount,
            result.Status.ToString());

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _cancelAppointmentHandler.Handle(new CancelAppointmentCommand(id), ct);

        return NoContent();
    }
}
