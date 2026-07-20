namespace RoomBooking.Application.Abstractions;

public interface ICurrentUserService
{
    Guid UserId { get; }
    string UserName { get; }
}
