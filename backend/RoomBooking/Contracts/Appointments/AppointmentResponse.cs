namespace RoomBooking.Contracts.Appointments;

public record AppointmentResponse(
    Guid Id,
    string RoomId,
    DateTime Start,
    DateTime End,
    string Title,
    int AttendeeCount,
    string Status);
