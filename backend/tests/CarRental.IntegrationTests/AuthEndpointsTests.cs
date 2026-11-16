using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>/api/auth</c>: registration, sign-in, sign-out and the current user, over HTTPS because the session cookie is
/// <c>Secure</c>.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class AuthEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri RegisterUri = new($"{ApiEndpoints.AuthPrefix}/register", UriKind.Relative);
    private static readonly Uri LoginUri = new($"{ApiEndpoints.AuthPrefix}/login", UriKind.Relative);
    private static readonly Uri LogoutUri = new($"{ApiEndpoints.AuthPrefix}/logout", UriKind.Relative);
    private static readonly Uri MeUri = new($"{ApiEndpoints.AuthPrefix}/me", UriKind.Relative);

    [Fact]
    public async Task Register_CreatesCustomerAndSignsIn()
    {
        using var client = CreateClient();
        var request = NewRegisterRequest();

        var response = await client.PostAsJsonAsync(RegisterUri, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(MeUri.OriginalString, response.Headers.Location?.OriginalString);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), header => header.Contains("expires=", StringComparison.OrdinalIgnoreCase));

        var created = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        AssertCustomer(request, created);

        var me = await client.GetAsync(MeUri);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var current = await me.Content.ReadFromJsonAsync<CurrentUserResponse>();
        AssertCustomer(request, current);
        Assert.Equal(created!.Id, current!.Id);
    }

    [Fact]
    public async Task Register_WithExistingEmailInDifferentCase_Returns409EmailTaken()
    {
        using var client = CreateClient();
        var request = NewRegisterRequest();
        (await client.PostAsJsonAsync(RegisterUri, request)).EnsureSuccessStatusCode();
        using var other = CreateClient();

        var response = await other.PostAsJsonAsync(RegisterUri, request with { Email = request.Email.ToUpperInvariant() });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Identity.EmailTaken");
    }

    [Fact]
    public async Task Register_WithInvalidData_Returns400ValidationFailedWithCodesPerField()
    {
        using var client = CreateClient();
        var request = new RegisterRequest("not-an-email", "weak", string.Empty, new string('x', 200), "abc");

        var response = await client.PostAsJsonAsync(RegisterUri, request);

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Identity.InvalidEmail"], Codes(body, "email"));
        Assert.Equal(["Identity.PasswordTooWeak"], Codes(body, "password"));
        Assert.Equal(["Identity.FirstNameRequired"], Codes(body, "firstName"));
        Assert.Equal(["Identity.LastNameTooLong"], Codes(body, "lastName"));
        Assert.Equal(["Identity.InvalidPhoneNumber"], Codes(body, "phoneNumber"));
    }

    [Fact]
    public async Task Register_WithEmailIdentityRejectsAsUserName_Returns400InvalidEmail()
    {
        using var client = CreateClient();
        var request = NewRegisterRequest() with { Email = $"o'brien-{Guid.NewGuid():N}@test.local" };

        var response = await client.PostAsJsonAsync(RegisterUri, request);

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Identity.InvalidEmail"], Codes(body, "email"));
    }

    [Fact]
    public async Task Login_WithCorrectCredentials_ReturnsCurrentUserAndSignsIn()
    {
        var request = await RegisterAsync();
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync(LoginUri, new LoginRequest(request.Email, request.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertCustomer(request, await response.Content.ReadFromJsonAsync<CurrentUserResponse>());

        var me = await client.GetAsync(MeUri);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        AssertCustomer(request, await me.Content.ReadFromJsonAsync<CurrentUserResponse>());
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401InvalidCredentials()
    {
        var request = await RegisterAsync();
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync(LoginUri, new LoginRequest(request.Email, "Wrong-Password-1!"));

        await AssertProblemCodeAsync(response, HttpStatusCode.Unauthorized, "Identity.InvalidCredentials");
    }

    [Fact]
    public async Task Login_WithUnknownEmail_Returns401InvalidCredentials()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync(
            LoginUri, new LoginRequest($"{Guid.NewGuid():N}@test.local", TestUsers.Password));

        await AssertProblemCodeAsync(response, HttpStatusCode.Unauthorized, "Identity.InvalidCredentials");
    }

    [Fact]
    public async Task Login_WithMissingFields_Returns400ValidationFailed()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync(LoginUri, new LoginRequest(string.Empty, string.Empty));

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Identity.EmailRequired"], Codes(body, "email"));
        Assert.Equal(["Identity.PasswordRequired"], Codes(body, "password"));
    }

    [Fact]
    public async Task Login_AfterMaxFailedAttempts_Returns401LockedOutEvenWithCorrectPassword()
    {
        var request = await RegisterAsync();
        using var client = CreateClient();
        var wrong = new LoginRequest(request.Email, "Wrong-Password-1!");

        for (var attempt = 1; attempt < SecurityServiceCollectionExtensions.MaxFailedAccessAttempts; attempt++)
        {
            var failed = await client.PostAsJsonAsync(LoginUri, wrong);
            await AssertProblemCodeAsync(failed, HttpStatusCode.Unauthorized, "Identity.InvalidCredentials");
        }

        var last = await client.PostAsJsonAsync(LoginUri, wrong);
        await AssertProblemCodeAsync(last, HttpStatusCode.Unauthorized, "Identity.LockedOut");

        var correct = await client.PostAsJsonAsync(LoginUri, new LoginRequest(request.Email, request.Password));
        await AssertProblemCodeAsync(correct, HttpStatusCode.Unauthorized, "Identity.LockedOut");
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        using var client = CreateClient();
        (await client.PostAsJsonAsync(RegisterUri, NewRegisterRequest())).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(MeUri)).StatusCode);

        var logout = await client.PostAsync(LogoutUri, content: null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(MeUri)).StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutSession_Returns204()
    {
        using var client = CreateClient();

        var response = await client.PostAsync(LogoutUri, content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutCookie_Returns401ProblemDetails()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(MeUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Me_ForStaffUserSignedInThroughLogin_ReturnsStaffRole()
    {
        using var client = CreateClient();
        var user = await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        var response = await client.GetAsync(MeUri);

        var current = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.Equal(user.Id, current?.Id);
        Assert.Equal([Roles.Staff], current?.Roles);
    }

    /// <summary>
    /// Empty while no module maps back-office endpoints, but fails for any endpoint added to these route groups
    /// without the group's policy.
    /// </summary>
    [Fact]
    public void StaffAndAdminRouteGroups_RequireTheirPolicyOnEveryEndpoint()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        AssertPolicy(endpoints, ApiEndpoints.StaffPrefix, AuthPolicy.Staff);
        AssertPolicy(endpoints, ApiEndpoints.AdminPrefix, AuthPolicy.Admin);
    }

    private static void AssertPolicy(List<RouteEndpoint> endpoints, string prefix, string policy)
    {
        var inGroup = endpoints.Where(endpoint =>
            endpoint.RoutePattern.RawText?.StartsWith($"{prefix}/", StringComparison.OrdinalIgnoreCase) == true
            || string.Equals(endpoint.RoutePattern.RawText, prefix, StringComparison.OrdinalIgnoreCase));

        foreach (var endpoint in inGroup)
        {
            var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(data => data.Policy);
            Assert.True(
                policies.Contains(policy, StringComparer.Ordinal),
                $"{endpoint.RoutePattern.RawText} must require the {policy} policy.");
        }
    }

    private static RegisterRequest NewRegisterRequest() =>
        new($"{Guid.NewGuid():N}@test.local", TestUsers.Password, "Jan", "Kowalski", "+48 600 100 200");

    private static void AssertCustomer(RegisterRequest request, CurrentUserResponse? user)
    {
        Assert.NotNull(user);
        Assert.True(user.Id > 0);
        Assert.Equal(request.Email, user.Email);
        Assert.Equal(request.FirstName, user.FirstName);
        Assert.Equal(request.LastName, user.LastName);
        Assert.Equal([Roles.Customer], user.Roles);
    }

    private static async Task AssertProblemCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }

    private static async Task<JsonDocument> AssertValidationFailedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation.Failed", body.RootElement.GetProperty("code").GetString());

        return body;
    }

    private static string[] Codes(JsonDocument body, string field) =>
        [.. body.RootElement.GetProperty("codes").GetProperty(field).EnumerateArray().Select(code => code.GetString()!)];

    private async Task<RegisterRequest> RegisterAsync()
    {
        using var client = CreateClient();
        var request = NewRegisterRequest();
        (await client.PostAsJsonAsync(RegisterUri, request)).EnsureSuccessStatusCode();

        return request;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
