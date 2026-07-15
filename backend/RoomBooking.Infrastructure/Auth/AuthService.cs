using Microsoft.AspNetCore.Identity;
using RoomBooking.Application.Abstractions;
using RoomBooking.Infrastructure.Identity;

namespace RoomBooking.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtTokenGenerator _tokenGenerator;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        JwtTokenGenerator tokenGenerator)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<AuthResult?> LoginAsync(string userName, string password, CancellationToken ct)
    {
        var user = await _userManager.FindByNameAsync(userName);
        if (user is null)
            return null;

        var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: false);
        if (!result.Succeeded)
            return null;

        var (token, expiresAtUtc) = _tokenGenerator.Generate(user);
        return new AuthResult(token, expiresAtUtc, user.Id, user.UserName!);
    }
}
