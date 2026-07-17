using System.ComponentModel.DataAnnotations;

namespace RoomBooking.Contracts.Rooms;

public class ListAvailableRoomsRequest
{
    [Required]
    public DateTime? Start { get; set; }

    [Required]
    public DateTime? End { get; set; }
}
