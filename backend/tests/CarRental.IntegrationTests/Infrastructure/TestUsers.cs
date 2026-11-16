using System.Net.Http.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Users with a unique e-mail, created directly and signed in through the real login endpoint.
/// </summary>
internal static class TestUsers
{
    public const string Password = "Test-Password-123!";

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

    /// <summary>
    /// Creates a user with the role (staff and administrators cannot register publicly) and signs it in through
    /// <c>POST /api/auth/login</c>, leaving the session cookie in the client's cookie container.
    /// </summary>
    public static async Task<ApplicationUser> SignInAsync(HttpClient client, IServiceProvider services, string role)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var user = await CreateAsync(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), role);

        var response = await client.PostAsJsonAsync(
            new Uri($"{ApiEndpoints.AuthPrefix}/login", UriKind.Relative),
            new LoginRequest(user.Email!, Password));
        response.EnsureSuccessStatusCode();

        return user;
    }
}
