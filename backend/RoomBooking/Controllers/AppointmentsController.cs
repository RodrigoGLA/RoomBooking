using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.Appointments;
using RoomBooking.Contracts.Appointments;

namespace RoomBooking.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly CreateAppointmentHandler _createAppointmentHandler;

    public AppointmentsController(CreateAppointmentHandler createAppointmentHandler)
    {
        _createAppointmentHandler = createAppointmentHandler;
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
}
