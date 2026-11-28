using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// Phone in <c>GET /api/auth/me</c>, profile update <c>PUT /api/auth/me</c>, reservation numbers in the staff customer
/// list, and user counts and unlocking for administrators (CRS-113).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class IdentityExtrasEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri MeUri = new($"{ApiEndpoints.AuthPrefix}/me", UriKind.Relative);
    private static readonly Uri LoginUri = new($"{ApiEndpoints.AuthPrefix}/login", UriKind.Relative);
    private static readonly Uri CustomersUri = new($"{ApiEndpoints.StaffPrefix}/customers", UriKind.Relative);
    private static readonly Uri UsersUri = new($"{ApiEndpoints.AdminPrefix}/users", UriKind.Relative);
    private static readonly Uri CountsUri = new($"{ApiEndpoints.AdminPrefix}/users/counts", UriKind.Relative);

    // --- GET /api/auth/me --------------------------------------------------------------------------------------

    [Fact]
    public async Task Me_ReturnsThePhoneNumber()
    {
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer, phoneNumber: "+48 600 100 200");
        using var client = await LoginAsync(customer);

        var me = await GetJsonAsync(client, MeUri);

        Assert.Equal("+48 600 100 200", me.GetProperty("phoneNumber").GetString());
    }

    [Fact]
    public async Task Me_AccountWithoutPhone_ReturnsNull()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        var me = await GetJsonAsync(client, MeUri);

        Assert.Equal(JsonValueKind.Null, me.GetProperty("phoneNumber").ValueKind);
    }

    // --- PUT /api/auth/me --------------------------------------------------------------------------------------

    [Fact]
    public async Task UpdateProfile_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.PutAsJsonAsync(MeUri, ValidProfile());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProfile_SavesTrimmedDataAndKeepsTheEmail()
    {
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer, phoneNumber: "600100200");
        using var client = await LoginAsync(customer);

        var response = await client.PutAsJsonAsync(
            MeUri,
            new UpdateProfileRequest("  Anna ", " Nowak-Kowalska ", "+48 700-200-300 "));

        response.EnsureSuccessStatusCode();
        var updated = JsonElement.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Anna", updated.GetProperty("firstName").GetString());
        Assert.Equal("Nowak-Kowalska", updated.GetProperty("lastName").GetString());
        Assert.Equal("+48 700-200-300", updated.GetProperty("phoneNumber").GetString());
        Assert.Equal(customer.Email, updated.GetProperty("email").GetString());
        Assert.Equal(["Customer"], updated.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));

        var me = await GetJsonAsync(client, MeUri);
        Assert.Equal("Anna", me.GetProperty("firstName").GetString());
        Assert.Equal("+48 700-200-300", me.GetProperty("phoneNumber").GetString());
    }

    [Fact]
    public async Task UpdateProfile_EmailInTheBody_IsIgnored()
    {
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer, phoneNumber: "600100200");
        using var client = await LoginAsync(customer);

        var response = await client.PutAsJsonAsync(
            MeUri,
            new { firstName = "Jan", lastName = "Nowak", phoneNumber = "600100200", email = "changed@test.local" });

        response.EnsureSuccessStatusCode();
        Assert.Equal(customer.Email, (await GetJsonAsync(client, MeUri)).GetProperty("email").GetString());
    }

    [Fact]
    public async Task UpdateProfile_StaffMember_CanCorrectTheirData()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        var response = await client.PutAsJsonAsync(MeUri, ValidProfile());

        response.EnsureSuccessStatusCode();
        Assert.Equal("Kowalski", (await GetJsonAsync(client, MeUri)).GetProperty("lastName").GetString());
    }

    [Fact]
    public async Task UpdateProfile_InvalidData_ReturnsACodeForEachFieldAndChangesNothing()
    {
        var customer = await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, firstName: "Ewa", lastName: "Lis", phoneNumber: "600100200");
        using var client = await LoginAsync(customer);

        var response = await client.PutAsJsonAsync(MeUri, new UpdateProfileRequest(" ", string.Empty, "12345"));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Identity.FirstNameRequired"], codes["firstName"]);
        Assert.Equal(["Identity.LastNameRequired"], codes["lastName"]);
        Assert.Equal(["Identity.InvalidPhoneNumber"], codes["phoneNumber"]);

        var me = await GetJsonAsync(client, MeUri);
        Assert.Equal("Ewa", me.GetProperty("firstName").GetString());
        Assert.Equal("600100200", me.GetProperty("phoneNumber").GetString());
    }

    // --- GET /api/staff/customers ------------------------------------------------------------------------------

    [Fact]
    public async Task Customers_ShowTheNumberOfReservationsAndTheLatestOne()
    {
        using var staff = await SignInAsync(Roles.Staff);
        var token = TestAccounts.NewToken();
        var withReservations = await TestAccounts.CreateAsync(factory.Services, Roles.Customer, lastName: $"Many{token}");
        var withoutReservations = await TestAccounts.CreateAsync(factory.Services, Roles.Customer, lastName: $"None{token}");
        var earlier = new DateTimeOffset(2038, 2, 1, 9, 0, 0, TimeSpan.Zero);
        var latest = new DateTimeOffset(2038, 8, 1, 9, 0, 0, TimeSpan.Zero);

        // The test data writes created_at = start_at; a cancelled reservation counts too.
        await InsertReservationAsync(withReservations.Id, ReservationStatus.Completed, earlier);
        await InsertReservationAsync(withReservations.Id, ReservationStatus.Cancelled, latest);

        var page = await GetJsonAsync(staff, new Uri($"{CustomersUri}?search={token}", UriKind.Relative));

        var items = page.GetProperty("items").EnumerateArray().ToDictionary(item => item.GetProperty("id").GetInt64());
        Assert.Equal(2, items[withReservations.Id].GetProperty("reservationCount").GetInt32());
        Assert.Equal(latest, items[withReservations.Id].GetProperty("lastReservationAt").GetDateTimeOffset());
        Assert.Equal(0, items[withoutReservations.Id].GetProperty("reservationCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, items[withoutReservations.Id].GetProperty("lastReservationAt").ValueKind);
    }

    // --- GET /api/admin/users/counts ---------------------------------------------------------------------------

    [Fact]
    public async Task Counts_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(CountsUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Staff)]
    public async Task Counts_ForNonAdministrator_Returns403(string role)
    {
        using var client = await SignInAsync(role);

        var response = await client.GetAsync(CountsUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Counts_CountAccountsByRoleAndLock()
    {
        using var admin = await SignInAsync(Roles.Admin);
        var before = await GetJsonAsync(admin, CountsUri);

        await TestAccounts.CreateAsync(factory.Services, Roles.Customer);
        await TestAccounts.CreateAsync(factory.Services, Roles.Staff);
        await TestAccounts.CreateAsync(factory.Services, Roles.Staff);
        await TestAccounts.CreateAsync(factory.Services, Roles.Admin);
        var lockedByAdmin = await TestAccounts.CreateAsync(factory.Services, Roles.Staff);
        (await admin.PostAsync(LockUri(lockedByAdmin.Id), content: null)).EnsureSuccessStatusCode();
        var lockedOut = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);
        await FailSignInUntilLockedOutAsync(lockedOut);

        var after = await GetJsonAsync(admin, CountsUri);

        Assert.Equal(6, Delta("all"));
        Assert.Equal(3, Delta("staff"));
        Assert.Equal(1, Delta("admins"));
        Assert.Equal(2, Delta("locked"));

        int Delta(string field) => after.GetProperty(field).GetInt32() - before.GetProperty(field).GetInt32();
    }

    // --- POST /api/admin/users/{id}/unlock ---------------------------------------------------------------------

    [Fact]
    public async Task Unlock_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.PostAsync(UnlockUri(1), content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unlock_ForStaff_Returns403()
    {
        using var client = await SignInAsync(Roles.Staff);

        var response = await client.PostAsync(UnlockUri(1), content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unlock_AccountLockedByAdministrator_CanSignInAgain()
    {
        using var admin = await SignInAsync(Roles.Admin);
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);
        (await admin.PostAsync(LockUri(customer.Id), content: null)).EnsureSuccessStatusCode();

        var response = await admin.PostAsync(UnlockUri(customer.Id), content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertCanSignInAsync(customer);
        var details = await GetJsonAsync(admin, new Uri($"{UsersUri}/{customer.Id}", UriKind.Relative));
        Assert.False(details.GetProperty("isLocked").GetBoolean());
    }

    [Fact]
    public async Task Unlock_TemporaryLockoutAfterFailedSignIns_CanSignInAgain()
    {
        using var admin = await SignInAsync(Roles.Admin);
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);
        await FailSignInUntilLockedOutAsync(customer);

        var response = await admin.PostAsync(UnlockUri(customer.Id), content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertCanSignInAsync(customer);
    }

    [Fact]
    public async Task Unlock_AccountThatIsNotLocked_Returns204()
    {
        using var admin = await SignInAsync(Roles.Admin);
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);

        var first = await admin.PostAsync(UnlockUri(customer.Id), content: null);
        var second = await admin.PostAsync(UnlockUri(customer.Id), content: null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        await AssertCanSignInAsync(customer);
    }

    [Fact]
    public async Task Unlock_UnknownUser_Returns404UserNotFound()
    {
        using var admin = await SignInAsync(Roles.Admin);

        var response = await admin.PostAsync(UnlockUri(long.MaxValue), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Identity.UserNotFound");
    }

    [Fact]
    public async Task Unlock_Self_Returns409CannotModifyOwnAccount()
    {
        using var client = CreateClient();
        var self = await TestUsers.SignInAsync(client, factory.Services, Roles.Admin);

        var response = await client.PostAsync(UnlockUri(self.Id), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Identity.CannotModifyOwnAccount");
    }

    private async Task FailSignInUntilLockedOutAsync(ApplicationUser user)
    {
        using var client = CreateClient();
        for (var attempt = 0; attempt < SecurityServiceCollectionExtensions.MaxFailedAccessAttempts; attempt++)
        {
            await client.PostAsJsonAsync(LoginUri, new LoginRequest(user.Email!, "Wrong-Password-1!"));
        }

        // Identity.LockedOut is the temporary lockout; Identity.AccountLocked is the lock by an administrator.
        var login = await TestAccounts.LoginAsync(client, user);
        await ReservationTestData.AssertProblemCodeAsync(login, HttpStatusCode.Unauthorized, "Identity.LockedOut");
    }

    private async Task AssertCanSignInAsync(ApplicationUser user)
    {
        using var client = CreateClient();

        (await TestAccounts.LoginAsync(client, user)).EnsureSuccessStatusCode();
    }

    private async Task InsertReservationAsync(long customerId, ReservationStatus status, DateTimeOffset startAt)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, startAt.AddDays(2), status,
            customerId: customerId);
    }

    private static UpdateProfileRequest ValidProfile() => new("Jan", "Kowalski", "+48 600 100 200");

    private static Uri LockUri(long id) => new($"{UsersUri}/{id}/lock", UriKind.Relative);

    private static Uri UnlockUri(long id) => new($"{UsersUri}/{id}/unlock", UriKind.Relative);

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, Uri uri)
    {
        var response = await client.GetAsync(uri);
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<HttpClient> LoginAsync(ApplicationUser user)
    {
        var client = CreateClient();
        (await TestAccounts.LoginAsync(client, user)).EnsureSuccessStatusCode();

        return client;
    }

    private async Task<HttpClient> SignInAsync(string role)
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
