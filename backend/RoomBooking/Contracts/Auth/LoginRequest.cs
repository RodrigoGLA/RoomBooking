using System.ComponentModel.DataAnnotations;

namespace RoomBooking.Contracts.Auth;

public class LoginRequest
{
    [Required]
    public string UserName { get; set; } = default!;

    [Required]
    public string Password { get; set; } = default!;
}
