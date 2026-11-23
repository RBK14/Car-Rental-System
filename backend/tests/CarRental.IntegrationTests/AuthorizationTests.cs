using System.Net;
using System.Net.Http.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CarRental.IntegrationTests;

/// <summary>
/// Session cookie, role policies and lockout. Protected endpoints answer 401/403 as ProblemDetails instead of
/// redirecting to a login page.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class AuthorizationTests(CarRentalApiFactory factory) : IDisposable
{
    private const string StaffPath = "/api/staff/test-probe";
    private const string AdminPath = "/api/admin/test-probe";

    private readonly WebApplicationFactory<Program> _factory = factory.WithWebHostBuilder(builder =>
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, ProtectedEndpointsStartupFilter>()));

    [Fact]
    public async Task AnonymousRequest_Returns401ProblemDetailsWithoutRedirect()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(new Uri(StaffPath, UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Customer_OnStaffEndpoint_Returns403ProblemDetailsWithoutRedirect()
    {
        using var client = await SignedInClientAsync(Roles.Customer);

        var response = await client.GetAsync(new Uri(StaffPath, UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.Forbidden);
        Assert.Null(response.Headers.Location);
    }

    [Theory]
    [InlineData(Roles.Customer, StaffPath, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Staff, StaffPath, HttpStatusCode.OK)]
    [InlineData(Roles.Admin, StaffPath, HttpStatusCode.OK)]
    [InlineData(Roles.Customer, AdminPath, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Staff, AdminPath, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Admin, AdminPath, HttpStatusCode.OK)]
    public async Task RolePolicies_AllowStaffAndAdminOnStaffEndpointsAndOnlyAdminOnAdminEndpoints(
        string role, string path, HttpStatusCode expected)
    {
        using var client = await SignedInClientAsync(role);

        var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task SessionCookie_IsHttpOnlySecureAndSameSiteStrict()
    {
        using var client = CreateClient();

        var user = await CreateUserAsync(Roles.Customer);

        var response = await client.PostAsJsonAsync(
            new Uri($"{ApiEndpoints.AuthPrefix}/login", UriKind.Relative),
            new LoginRequest(user.Email!, TestUsers.Password));

        response.EnsureSuccessStatusCode();
        var cookieName = _factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme).Cookie.Name;
        var cookie = Assert.Single(
            response.Headers.GetValues("Set-Cookie"),
            header => header.StartsWith($"{cookieName}=", StringComparison.Ordinal));
        var attributes = cookie.Split(';', StringSplitOptions.TrimEntries).Skip(1).ToList();
        Assert.Contains("httponly", attributes, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("secure", attributes, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", attributes, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FailedPasswords_LockOutTheAccountAfterMaxAttempts()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var user = await TestUsers.CreateAsync(userManager, Roles.Customer);

        for (var attempt = 1; attempt < SecurityServiceCollectionExtensions.MaxFailedAccessAttempts; attempt++)
        {
            var failed = await signInManager.CheckPasswordSignInAsync(user, "Wrong-Password-1!", lockoutOnFailure: true);
            Assert.False(failed.Succeeded);
            Assert.False(failed.IsLockedOut);
        }

        var last = await signInManager.CheckPasswordSignInAsync(user, "Wrong-Password-1!", lockoutOnFailure: true);
        Assert.True(last.IsLockedOut);

        // Even the correct password is rejected while the lockout lasts.
        var correct = await signInManager.CheckPasswordSignInAsync(user, TestUsers.Password, lockoutOnFailure: true);
        Assert.False(correct.Succeeded);
        Assert.True(correct.IsLockedOut);
        Assert.True(await userManager.GetLockoutEndDateAsync(user) > DateTimeOffset.UtcNow);
    }

    [Theory]
    [InlineData("Abcde1!", "PasswordTooShort")]
    [InlineData("abcdef1!", "PasswordRequiresUpper")]
    [InlineData("ABCDEF1!", "PasswordRequiresLower")]
    [InlineData("Abcdefg!", "PasswordRequiresDigit")]
    [InlineData("Abcdefg1", "PasswordRequiresNonAlphanumeric")]
    public async Task PasswordPolicy_RejectsPasswordsBreakingARule(string password, string expectedError)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = $"{Guid.NewGuid():N}@test.local";

        var result = await userManager.CreateAsync(new ApplicationUser { UserName = email, Email = email }, password);

        var error = Assert.Single(result.Errors);
        Assert.Equal(expectedError, error.Code);
    }

    [Fact]
    public async Task PasswordPolicy_AcceptsEightCharactersWithAllCharacterClasses()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = $"{Guid.NewGuid():N}@test.local";

        var result = await userManager.CreateAsync(new ApplicationUser { UserName = email, Email = email }, "Abcdef1!");

        TestUsers.EnsureSucceeded(result);
    }

    /// <summary>
    /// Registration validates passwords with <see cref="PasswordPolicy"/> before <c>UserManager</c> runs, so both must
    /// agree on every password, or the API would reject passwords the policy allows (or report them late).
    /// </summary>
    [Theory]
    [InlineData("Abcdef1!")]
    [InlineData("Abcdef1é")]
    [InlineData("Abcd 1ef")]
    [InlineData("Abcde1!")]
    [InlineData("abcdef1!")]
    [InlineData("ABCDEF1!")]
    [InlineData("Abcdefg!")]
    [InlineData("Abcdefg1")]
    [InlineData("12345678")]
    public async Task PasswordPolicy_AgreesWithIdentityPasswordValidators(string password)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser();

        var results = await Task.WhenAll(
            userManager.PasswordValidators.Select(validator => validator.ValidateAsync(userManager, user, password)));
        var identityAccepts = results.All(result => result.Succeeded);

        Assert.Equal(identityAccepts, PasswordPolicy.IsSatisfiedBy(password, userManager.Options.Password));
    }

    [Fact]
    public void SessionCookie_LastsFourteenDaysWithSlidingExpiration()
    {
        var options = _factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);

        Assert.Equal(TimeSpan.FromDays(14), options.ExpireTimeSpan);
        Assert.True(options.SlidingExpiration);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    /// <summary>
    /// The session cookie is <c>Secure</c>, so the client must talk HTTPS for its cookie container to send it back.
    /// </summary>
    private HttpClient CreateClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private async Task<HttpClient> SignedInClientAsync(string role)
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, _factory.Services, role);

        return client;
    }

    private async Task<ApplicationUser> CreateUserAsync(string role)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        return await TestUsers.CreateAsync(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), role);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)expected, problem?.Status);
    }

    /// <summary>
    /// Adds endpoints protected by the Staff and Admin policies. They run after the API pipeline, inside its error handling and
    /// authentication; authorization runs again here because these endpoints are routed separately.
    /// </summary>
    private sealed class ProtectedEndpointsStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.UseRouting();
            app.UseAuthorization();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapGet(StaffPath, () => TypedResults.Ok()).RequireAuthorization(AuthPolicy.Staff);
                endpoints.MapGet(AdminPath, () => TypedResults.Ok()).RequireAuthorization(AuthPolicy.Admin);
            });
        };
    }
}
