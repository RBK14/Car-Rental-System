using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>/api/admin/users</c>: account browsing, staff account creation, role changes and locking, including the end of
/// the sessions of locked accounts and of accounts whose role changed.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class UserEndpointsTests(CarRentalApiFactory factory) : IDisposable
{
    private static readonly Uri UsersUri = new($"{ApiEndpoints.AdminPrefix}/users", UriKind.Relative);
    private static readonly Uri MeUri = new($"{ApiEndpoints.AuthPrefix}/me", UriKind.Relative);

    private static readonly string[] EmailPrefixes = ["a", "c", "b"];

    // Re-validates the security stamp on every request instead of once a minute, so session invalidation is observable.
    private readonly WebApplicationFactory<Program> _immediateValidation = factory.WithWebHostBuilder(builder =>
        builder.ConfigureServices(services =>
            services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero)));

    [Fact]
    public async Task List_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(UsersUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Staff)]
    public async Task List_ForNonAdministrator_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.GetAsync(UsersUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_StaffUser_Returns201AndTheUserCanSignIn()
    {
        using var admin = await SignInAdminAsync();
        var email = NewEmail();

        var response = await admin.PostAsJsonAsync(UsersUri, NewUser(email, "Jan", "Staffowski", Roles.Staff));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var created = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetInt64();
        Assert.Equal($"{UsersUri.OriginalString}/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal(JsonValueKind.Null, created.RootElement.GetProperty("phoneNumber").ValueKind);

        var fetched = await admin.GetAsync(response.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        using var user = JsonDocument.Parse(await fetched.Content.ReadAsStringAsync());
        Assert.Equal(id, user.RootElement.GetProperty("id").GetInt64());
        Assert.Equal(email, user.RootElement.GetProperty("email").GetString());
        Assert.Equal("Jan", user.RootElement.GetProperty("firstName").GetString());
        Assert.Equal("Staffowski", user.RootElement.GetProperty("lastName").GetString());
        Assert.Equal(["Staff"], Strings(user.RootElement.GetProperty("roles")));
        Assert.False(user.RootElement.GetProperty("isLocked").GetBoolean());

        using var staff = CreateClient();
        var login = await staff.PostAsJsonAsync(
            new Uri($"{ApiEndpoints.AuthPrefix}/login", UriKind.Relative),
            new { email, password = TestUsers.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var me = await staff.GetAsync(MeUri);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var current = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        Assert.Equal(["Staff"], Strings(current.RootElement.GetProperty("roles")));
    }

    [Fact]
    public async Task Create_WithPhoneNumber_ReturnsIt()
    {
        using var admin = await SignInAdminAsync();
        var request = NewUser(NewEmail(), "Anna", "Phone", Roles.Admin, "+48 600-123 456");

        var response = await admin.PostAsJsonAsync(UsersUri, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("+48 600-123 456", body.RootElement.GetProperty("phoneNumber").GetString());
        Assert.Equal(["Admin"], Strings(body.RootElement.GetProperty("roles")));
    }

    [Fact]
    public async Task Create_WithExistingEmail_Returns409EmailTaken()
    {
        using var admin = await SignInAdminAsync();
        var email = NewEmail();
        (await admin.PostAsJsonAsync(UsersUri, NewUser(email, "A", "B", Roles.Staff))).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync(UsersUri, NewUser(email.ToUpperInvariant(), "A", "B", Roles.Staff));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Identity.EmailTaken");
    }

    [Fact]
    public async Task Create_WithCustomerRole_Returns400InvalidStaffRole()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PostAsJsonAsync(UsersUri, NewUser(NewEmail(), "A", "B", Roles.Customer));

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Identity.InvalidStaffRole"], Codes(body, "role"));
    }

    [Fact]
    public async Task Create_WithWeakPassword_Returns400PasswordTooWeak()
    {
        using var admin = await SignInAdminAsync();
        var request = NewUser(NewEmail(), "A", "B", Roles.Staff) with { Password = "weak" };

        var response = await admin.PostAsJsonAsync(UsersUri, request);

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Identity.PasswordTooWeak"], Codes(body, "password"));
    }

    [Fact]
    public async Task List_SearchByUniqueLastName_FindsExactlyTheUser()
    {
        using var admin = await SignInAdminAsync();
        var token = TestAccounts.NewToken();
        var user = await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Find{token}");
        await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Other{token}");

        using var page = await GetAsync(admin, $"{UsersUri}?search=find{token}");

        var item = Assert.Single(page.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(user.Id, item.GetProperty("id").GetInt64());
        Assert.Equal(1, page.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_SearchByFullName_FindsTheUser()
    {
        using var admin = await SignInAdminAsync();
        var token = TestAccounts.NewToken();
        var user = await TestAccounts.CreateAsync(
            factory.Services, Roles.Staff, firstName: $"Ewa{token}", lastName: $"Nowak{token}");
        await TestAccounts.CreateAsync(factory.Services, Roles.Staff, firstName: $"Ola{token}", lastName: $"Nowak{token}");

        using var page = await GetAsync(admin, $"{UsersUri}?search={Uri.EscapeDataString($"nowak{token} ewa{token}")}");

        var item = Assert.Single(page.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(user.Id, item.GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task List_SearchWithPercent_MatchesLiterally()
    {
        using var admin = await SignInAdminAsync();
        var token = TestAccounts.NewToken();
        var literal = await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Lit{token}%x");
        var neighbour = await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Lit{token}Zx");

        // Unescaped, % would be a wildcard and also match the neighbour.
        using var page = await GetAsync(admin, $"{UsersUri}?search={Uri.EscapeDataString($"Lit{token}%x")}");

        var ids = Ids(page);
        Assert.Equal([literal.Id], ids);
        Assert.DoesNotContain(neighbour.Id, ids);
    }

    [Fact]
    public async Task List_SearchForPercentOnly_ReturnsOnlyAccountsContainingIt()
    {
        using var admin = await SignInAdminAsync();
        var token = TestAccounts.NewToken();
        var literal = await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Pct{token}%");
        await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Pct{token}");

        using var page = await GetAsync(admin, $"{UsersUri}?search=%25&pageSize=100");

        var items = page.RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(items, item => item.GetProperty("id").GetInt64() == literal.Id);
        Assert.All(items, item => Assert.Contains(
            '%',
            item.GetProperty("firstName").GetString() + item.GetProperty("lastName").GetString() + item.GetProperty("email").GetString()));
    }

    [Fact]
    public async Task List_FilteredByRole_ReturnsOnlyThatRole()
    {
        using var admin = await SignInAdminAsync();
        var token = TestAccounts.NewToken();
        var staff = await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Role{token}");
        await TestAccounts.CreateAsync(factory.Services, Roles.Admin, lastName: $"Role{token}");
        await TestAccounts.CreateAsync(factory.Services, Roles.Customer, lastName: $"Role{token}");

        using var filtered = await GetAsync(admin, $"{UsersUri}?search=Role{token}&role=Staff");
        using var all = await GetAsync(admin, $"{UsersUri}?search=Role{token}");

        Assert.Equal([staff.Id], Ids(filtered));
        Assert.All(
            filtered.RootElement.GetProperty("items").EnumerateArray(),
            item => Assert.Equal(["Staff"], Strings(item.GetProperty("roles"))));
        Assert.Equal(3, all.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_Paged_ReturnsPageSizeItemsAndTotalCount()
    {
        using var admin = await SignInAdminAsync();
        var token = TestAccounts.NewToken();
        for (var index = 0; index < 3; index++)
        {
            await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Page{token}");
        }

        using var first = await GetAsync(admin, $"{UsersUri}?search=Page{token}&pageSize=2&page=1");
        using var second = await GetAsync(admin, $"{UsersUri}?search=Page{token}&pageSize=2&page=2");

        Assert.Equal(2, first.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal(3, first.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, first.RootElement.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, first.RootElement.GetProperty("page").GetInt32());
        Assert.Equal(1, second.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal(2, second.RootElement.GetProperty("page").GetInt32());
        Assert.Empty(Ids(first).Intersect(Ids(second)));
    }

    [Fact]
    public async Task List_SortedByEmailDescending_OrdersTheUsers()
    {
        using var admin = await SignInAdminAsync();
        var token = TestAccounts.NewToken();
        var emails = EmailPrefixes.Select(prefix => $"{prefix}{token}@test.local").ToList();
        foreach (var email in emails)
        {
            await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Sort{token}", email: email);
        }

        using var page = await GetAsync(admin, $"{UsersUri}?search=Sort{token}&sort=-email");

        var returned = page.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("email").GetString()).ToList();
        Assert.Equal([$"c{token}@test.local", $"b{token}@test.local", $"a{token}@test.local"], returned);
    }

    [Fact]
    public async Task List_WithInvalidSort_Returns400InvalidSort()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.GetAsync(new Uri($"{UsersUri}?sort=password", UriKind.Relative));

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Paging.InvalidSort"], Codes(body, "sort"));
    }

    [Fact]
    public async Task List_WithUnknownRole_Returns400InvalidRole()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.GetAsync(new Uri($"{UsersUri}?role=Manager", UriKind.Relative));

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Identity.InvalidRole"], Codes(body, "role"));
    }

    [Fact]
    public async Task ChangeRole_StaffToAdmin_Returns200WithNewRoleAndIsIdempotent()
    {
        using var admin = await SignInAdminAsync();
        var staff = await TestAccounts.CreateAsync(factory.Services, Roles.Staff);

        var first = await admin.PutAsJsonAsync(RoleUri(staff.Id), new { role = Roles.Admin });
        var second = await admin.PutAsJsonAsync(RoleUri(staff.Id), new { role = Roles.Admin });

        foreach (var response in new[] { first, second })
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(staff.Id, body.RootElement.GetProperty("id").GetInt64());
            Assert.Equal(["Admin"], Strings(body.RootElement.GetProperty("roles")));
        }
    }

    [Fact]
    public async Task ChangeRole_WithInvalidRole_Returns400()
    {
        using var admin = await SignInAdminAsync();
        var staff = await TestAccounts.CreateAsync(factory.Services, Roles.Staff);

        var response = await admin.PutAsJsonAsync(RoleUri(staff.Id), new { role = Roles.Customer });

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Identity.InvalidStaffRole"], Codes(body, "role"));
    }

    [Fact]
    public async Task ChangeRole_OfCustomer_Returns409NotStaffAccount()
    {
        using var admin = await SignInAdminAsync();
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);

        var response = await admin.PutAsJsonAsync(RoleUri(customer.Id), new { role = Roles.Staff });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Identity.NotStaffAccount");
    }

    [Fact]
    public async Task ChangeRole_OfSelf_Returns409CannotModifyOwnAccount()
    {
        using var client = CreateClient();
        var self = await TestUsers.SignInAsync(client, factory.Services, Roles.Admin);

        var response = await client.PutAsJsonAsync(RoleUri(self.Id), new { role = Roles.Staff });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Identity.CannotModifyOwnAccount");
    }

    [Fact]
    public async Task ChangeRole_OfUnknownUser_Returns404UserNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PutAsJsonAsync(RoleUri(long.MaxValue), new { role = Roles.Staff });

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Identity.UserNotFound");
    }

    [Fact]
    public async Task Get_UnknownUser_Returns404UserNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.GetAsync(new Uri($"{UsersUri}/{long.MaxValue}", UriKind.Relative));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Identity.UserNotFound");
    }

    [Fact]
    public async Task Lock_Customer_Returns204AgainstRepeatedCallsAndBlocksSignIn()
    {
        using var admin = await SignInAdminAsync();
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);

        var first = await admin.PostAsync(LockUri(customer.Id), content: null);
        var second = await admin.PostAsync(LockUri(customer.Id), content: null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);

        using var other = CreateClient();
        var login = await TestAccounts.LoginAsync(other, customer);
        await AssertProblemCodeAsync(login, HttpStatusCode.Unauthorized, "Identity.AccountLocked");

        using var details = await GetAsync(admin, $"{UsersUri}/{customer.Id}");
        Assert.True(details.RootElement.GetProperty("isLocked").GetBoolean());
    }

    [Fact]
    public async Task Lock_Self_Returns409CannotModifyOwnAccount()
    {
        using var client = CreateClient();
        var self = await TestUsers.SignInAsync(client, factory.Services, Roles.Admin);

        var response = await client.PostAsync(LockUri(self.Id), content: null);

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Identity.CannotModifyOwnAccount");
    }

    [Fact]
    public async Task Lock_UnknownUser_Returns404UserNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PostAsync(LockUri(long.MaxValue), content: null);

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Identity.UserNotFound");
    }

    [Fact]
    public async Task Lock_AccountChangedConcurrently_Returns409ConcurrentModification()
    {
        using var admin = await SignInAdminAsync();
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);

        // Another writer changes the account and holds the row lock until it commits.
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var update = new NpgsqlCommand(
            "UPDATE identity.users SET concurrency_stamp = @stamp WHERE id = @id", connection, transaction))
        {
            update.Parameters.AddWithValue("stamp", Guid.NewGuid().ToString());
            update.Parameters.AddWithValue("id", customer.Id);
            await update.ExecuteNonQueryAsync();
        }

        // The request reads the committed (old) stamp, then its UPDATE waits for the row lock.
        var request = admin.PostAsync(LockUri(customer.Id), content: null);
        await WaitForBlockedUpdateAsync();
        await transaction.CommitAsync();

        // After the commit PostgreSQL re-checks "concurrency_stamp = @loaded" on the new row: no row matches.
        await AssertProblemCodeAsync(await request, HttpStatusCode.Conflict, "Identity.ConcurrentModification");

        using var details = await GetAsync(admin, $"{UsersUri}/{customer.Id}");
        Assert.False(details.RootElement.GetProperty("isLocked").GetBoolean());
    }

    [Fact]
    public async Task Lock_EndsExistingSessionsOfTheUser()
    {
        using var admin = CreateImmediateClient();
        await TestUsers.SignInAsync(admin, _immediateValidation.Services, Roles.Admin);
        using var session = CreateImmediateClient();
        var staff = await TestUsers.SignInAsync(session, _immediateValidation.Services, Roles.Staff);
        Assert.Equal(HttpStatusCode.OK, (await session.GetAsync(MeUri)).StatusCode);

        var locked = await admin.PostAsync(LockUri(staff.Id), content: null);

        Assert.Equal(HttpStatusCode.NoContent, locked.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync(MeUri)).StatusCode);
    }

    [Fact]
    public async Task ChangeRole_EndsExistingSessionsOfTheUser()
    {
        using var changer = CreateImmediateClient();
        await TestUsers.SignInAsync(changer, _immediateValidation.Services, Roles.Admin);
        using var session = CreateImmediateClient();
        var target = await TestUsers.SignInAsync(session, _immediateValidation.Services, Roles.Admin);
        Assert.Equal(HttpStatusCode.OK, (await session.GetAsync(UsersUri)).StatusCode);

        var changed = await changer.PutAsJsonAsync(RoleUri(target.Id), new { role = Roles.Staff });

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);

        // The role claim lives in the cookie. The new security stamp makes the cookie invalid, so the request is
        // anonymous (401), not a signed-in user lacking the admin role (403); only a new sign-in gets the 403.
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync(UsersUri)).StatusCode);

        var login = await TestAccounts.LoginAsync(session, target);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await session.GetAsync(UsersUri)).StatusCode);
    }

    [Fact]
    public void SecurityStampValidationInterval_IsConfigured()
    {
        var options = factory.Services.GetRequiredService<IOptions<SecurityStampValidatorOptions>>().Value;

        Assert.Equal(SecurityServiceCollectionExtensions.SecurityStampValidationInterval, options.ValidationInterval);
        Assert.Equal(TimeSpan.FromMinutes(1), options.ValidationInterval);
    }

    public void Dispose()
    {
        _immediateValidation.Dispose();
    }

    /// <summary>Waits until an update of <c>identity.users</c> is blocked on a row lock.</summary>
    private async Task WaitForBlockedUpdateAsync()
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var query = new NpgsqlCommand(
            """
            SELECT count(*) FROM pg_stat_activity
            WHERE wait_event_type = 'Lock' AND query ILIKE 'UPDATE identity.users%'
            """,
            connection);

        for (var attempt = 0; attempt < 100; attempt++)
        {
            if ((long)(await query.ExecuteScalarAsync())! > 0)
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("The lock request never waited for the row lock.");
    }

    private static Uri RoleUri(long id) => new($"{UsersUri.OriginalString}/{id}/role", UriKind.Relative);

    private static Uri LockUri(long id) => new($"{UsersUri.OriginalString}/{id}/lock", UriKind.Relative);

    private static string NewEmail() => $"{Guid.NewGuid():N}@test.local";

    private static CreateUserBody NewUser(string email, string firstName, string lastName, string role, string? phone = null) =>
        new(email, TestUsers.Password, firstName, lastName, phone, role);

    private static string[] Strings(JsonElement array) => [.. array.EnumerateArray().Select(value => value.GetString()!)];

    private static long[] Ids(JsonDocument page) =>
        [.. page.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64())];

    private static async Task<JsonDocument> GetAsync(HttpClient client, string uri)
    {
        var response = await client.GetAsync(new Uri(uri, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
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

    private static string[] Codes(JsonDocument body, string field) => Strings(body.RootElement.GetProperty("codes").GetProperty(field));

    private async Task<HttpClient> SignInAdminAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Admin);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private HttpClient CreateImmediateClient() =>
        _immediateValidation.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private sealed record CreateUserBody(
        string Email,
        string Password,
        string FirstName,
        string LastName,
        string? PhoneNumber,
        string Role);
}
