using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.Abstractions;
using RoomBooking.Contracts.Auth;

namespace RoomBooking.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;

    public AuthController(IAuthService authService, ICurrentUserService currentUserService)
    {
        _authService = authService;
        _currentUserService = currentUserService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(request.UserName, request.Password, ct);
        if (result is null)
            return Unauthorized();

        return Ok(result);
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new { userId = _currentUserService.UserId, userName = _currentUserService.UserName });
    }
}
