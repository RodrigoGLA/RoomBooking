using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace RoomBooking.Infrastructure.Identity;

public static class IdentitySeeder
{
    private const string SeedPassword = "TechnicalChallengePromtior";
    private static readonly string[] SeedUserNames = ["User1", "User2"];

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var userName in SeedUserNames)
        {
            if (await userManager.FindByNameAsync(userName) is not null)
                continue;

            var user = new ApplicationUser
            {
                UserName = userName,
                Email = $"{userName.ToLowerInvariant()}@roombooking.local",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, SeedPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed user '{userName}': {errors}");
            }
        }
    }
}
