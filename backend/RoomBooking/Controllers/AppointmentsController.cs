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

    public AppointmentsController(
        CreateAppointmentHandler createAppointmentHandler,
        CancelAppointmentHandler cancelAppointmentHandler)
    {
        _createAppointmentHandler = createAppointmentHandler;
        _cancelAppointmentHandler = cancelAppointmentHandler;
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
