namespace RoomBooking.Application.Appointments;

public record CreateAppointmentCommand(
    string RoomId,
    string Title,
    DateTime Start,
    DateTime End,
    int AttendeeCount);
