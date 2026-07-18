using System.ComponentModel.DataAnnotations;

namespace RoomBooking.Contracts.Chat;

public class SendChatMessageRequest
{
    [Required]
    [MaxLength(2000)]
    public string Message { get; set; } = default!;
}
