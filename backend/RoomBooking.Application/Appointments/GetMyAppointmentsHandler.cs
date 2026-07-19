using RoomBooking.Application.Abstractions;

namespace RoomBooking.Application.Appointments;

public class GetMyAppointmentsHandler
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly ICurrentUserService _currentUser;

    public GetMyAppointmentsHandler(IAppointmentRepository appointmentRepository, ICurrentUserService currentUser)
    {
        _appointmentRepository = appointmentRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<AppointmentResult>> Handle(CancellationToken ct)
    {
        var appointments = await _appointmentRepository.GetActiveByUserAsync(_currentUser.UserId, ct);

        return appointments
            .Select(a => new AppointmentResult(a.Id, a.RoomId, a.Range.Start, a.Range.End, a.Title, a.AttendeeCount, a.Status))
            .ToList();
    }
}
