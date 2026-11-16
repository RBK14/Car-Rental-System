using System.Globalization;
using System.Net.Http.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Committed accounts with chosen names and unique data, for tests that search, list or modify accounts through the API.
/// </summary>
internal static class TestAccounts
{
    /// <summary>A short unique token to put into names and e-mail addresses so searches find only the test's own rows.</summary>
    public static string NewToken() => Guid.NewGuid().ToString("N")[..12];

    /// <summary>A unique nine-digit phone number starting with 6, as digits only.</summary>
    public static string NewPhoneDigits() =>
        "6" + Random.Shared.Next(0, 100_000_000).ToString("D8", CultureInfo.InvariantCulture);

    public static async Task<ApplicationUser> CreateAsync(
        IServiceProvider services,
        string role,
        string? firstName = null,
        string? lastName = null,
        string? phoneNumber = null,
        string? email = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        email ??= $"{Guid.NewGuid():N}@test.local";
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName ?? "Test",
            LastName = lastName ?? role,
            PhoneNumber = phoneNumber,
        };

        TestUsers.EnsureSucceeded(await userManager.CreateAsync(user, TestUsers.Password));
        TestUsers.EnsureSucceeded(await userManager.AddToRoleAsync(user, role));

        return user;
    }

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(user);

        return await client.PostAsJsonAsync(
            new Uri($"{ApiEndpoints.AuthPrefix}/login", UriKind.Relative),
            new LoginRequest(user.Email!, TestUsers.Password));
    }
}
