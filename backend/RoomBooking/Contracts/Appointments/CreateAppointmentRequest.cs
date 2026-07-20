using System.ComponentModel.DataAnnotations;

namespace RoomBooking.Contracts.Appointments;

public class CreateAppointmentRequest
{
    [Required]
    public string RoomId { get; set; } = default!;

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = default!;

    [Required]
    public DateTime Start { get; set; }

    [Required]
    public DateTime End { get; set; }

    [Range(1, int.MaxValue)]
    public int AttendeeCount { get; set; }
}
