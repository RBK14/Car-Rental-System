using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Users with a unique e-mail, and a test endpoint signing one in, until <c>/api/auth/register</c> and
/// <c>/api/auth/login</c> exist.
/// </summary>
internal static class TestUsers
{
    public const string Password = "Test-Password-123!";

    /// <summary>Signs in a new user with the role in the last segment, e.g. <c>/test/sign-in/Customer</c>.</summary>
    public const string SignInPath = "/test/sign-in";

    public static async Task<ApplicationUser> CreateAsync(UserManager<ApplicationUser> userManager, string role)
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = "Test", LastName = role };

        EnsureSucceeded(await userManager.CreateAsync(user, Password));
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role));

        return user;
    }

    public static void EnsureSucceeded(IdentityResult result) =>
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));

    public static void MapSignIn(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{SignInPath}/{{role}}", async (
            string role,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager) =>
        {
            var user = await CreateAsync(userManager, role);
            await signInManager.SignInAsync(user, isPersistent: false);

            return TypedResults.NoContent();
        });
}
