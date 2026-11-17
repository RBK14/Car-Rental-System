using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Ends the session by expiring the cookie. Anonymous, so a client with an expired session can still clear it.
/// </summary>
internal static class Logout
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/logout", HandleAsync)
            .WithName("Logout")
            .AllowAnonymous();

    private static async Task<NoContent> HandleAsync(SignInManager<ApplicationUser> signInManager)
    {
        await signInManager.SignOutAsync();

        return TypedResults.NoContent();
    }
}
