using RoomBooking.Domain.Enums;

namespace RoomBooking.Application.Appointments;

public record CreateAppointmentResult(
    Guid Id,
    string RoomId,
    DateTime Start,
    DateTime End,
    string Title,
    int AttendeeCount,
    AppointmentStatus Status);
