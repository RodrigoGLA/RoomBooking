using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Common;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.ValueObjects;

namespace RoomBooking.Application.Appointments;

public class CreateAppointmentHandler
{
    private readonly IRoomRepository _roomRepository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly ICurrentUserService _currentUser;

    public CreateAppointmentHandler(
        IRoomRepository roomRepository,
        IAppointmentRepository appointmentRepository,
        ICurrentUserService currentUser)
    {
        _roomRepository = roomRepository;
        _appointmentRepository = appointmentRepository;
        _currentUser = currentUser;
    }

    public async Task<CreateAppointmentResult> Handle(CreateAppointmentCommand command, CancellationToken ct)
    {
        var room = await _roomRepository.GetByIdAsync(command.RoomId, ct)
            ?? throw new DomainException($"Room '{command.RoomId}' does not exist.");

        var range = TimeRange.Create(command.Start, command.End);

        if (await _appointmentRepository.HasOverlapAsync(room.Id, range.Start, range.End, ct))
            throw new DomainException($"Room '{room.Id}' is already booked for part of the requested time range.");

        var appointment = Appointment.Create(_currentUser.UserId, room, command.Title, range, command.AttendeeCount);

        await _appointmentRepository.AddAsync(appointment, ct);
        await _appointmentRepository.SaveChangesAsync(ct);

        return new CreateAppointmentResult(
            appointment.Id,
            appointment.RoomId,
            appointment.Range.Start,
            appointment.Range.End,
            appointment.Title,
            appointment.AttendeeCount,
            appointment.Status);
    }
}
