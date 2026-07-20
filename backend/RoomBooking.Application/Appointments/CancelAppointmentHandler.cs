using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Common;
using RoomBooking.Domain.Common;

namespace RoomBooking.Application.Appointments;

public class CancelAppointmentHandler
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly ICurrentUserService _currentUser;

    public CancelAppointmentHandler(
        IAppointmentRepository appointmentRepository,
        ICurrentUserService currentUser)
    {
        _appointmentRepository = appointmentRepository;
        _currentUser = currentUser;
    }

    public async Task Handle(CancelAppointmentCommand command, CancellationToken ct)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(command.AppointmentId, ct)
            ?? throw new DomainException($"Appointment '{command.AppointmentId}' does not exist.");

        if (appointment.UserId != _currentUser.UserId)
            throw new ForbiddenException("You can only cancel your own appointments.");

        appointment.Cancel();

        await _appointmentRepository.SaveChangesAsync(ct);
    }
}
