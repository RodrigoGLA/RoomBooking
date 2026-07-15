namespace RoomBooking.Application.Abstractions;

public record AuthResult(string Token, DateTime ExpiresAtUtc, Guid UserId, string UserName);

public interface IAuthService
{
    Task<AuthResult?> LoginAsync(string userName, string password, CancellationToken ct);
}
