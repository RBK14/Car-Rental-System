using System.Net;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>/api/staff/customers</c>: the customer search for staff and the customer details with their reservations.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CustomerEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri CustomersUri = new($"{ApiEndpoints.StaffPrefix}/customers", UriKind.Relative);

    [Fact]
    public async Task List_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(CustomersUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(CustomersUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.Admin)]
    public async Task List_ForStaffAndAdmin_Returns200(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.GetAsync(CustomersUri);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task List_SearchByFirstLastNameAndEmail_FindsTheCustomer()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services,
            Roles.Customer,
            firstName: $"First{token}",
            lastName: $"Last{token}",
            email: $"mail{token}@test.local");

        foreach (var search in new[] { $"first{token}", $"LAST{token}", $"mail{token}@test" })
        {
            using var page = await GetAsync(staff, $"{CustomersUri}?search={Uri.EscapeDataString(search)}");

            Assert.Equal([customer.Id], Ids(page));
        }
    }

    [Fact]
    public async Task List_SearchByFullName_RequiresEveryWordInAnyField()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, firstName: $"Jan{token}", lastName: $"Kowalski{token}");
        await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, firstName: $"Anna{token}", lastName: $"Kowalski{token}");

        foreach (var search in new[] { $"Jan{token} Kowalski{token}", $"  kowalski{token}   jan{token} " })
        {
            using var page = await GetAsync(staff, $"{CustomersUri}?search={Uri.EscapeDataString(search)}");

            Assert.Equal([customer.Id], Ids(page));
        }

        using var none = await GetAsync(staff, $"{CustomersUri}?search={Uri.EscapeDataString($"Jan{token} Nowak{token}")}");
        Assert.Empty(Ids(none));
    }

    [Fact]
    public async Task List_SearchByPhoneNumber_IgnoresSpacesAndHyphens()
    {
        using var staff = await SignInStaffAsync();
        var digits = TestAccounts.NewPhoneDigits();
        var phone = $"+48 {digits[..3]}-{digits[3..6]} {digits[6..]}";
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer, phoneNumber: phone);

        var searches = new[]
        {
            digits,
            $"{digits[..3]}-{digits[3..6]}",
            $"{digits[3..6]} {digits[6..]}",
            phone,
            $"+48{digits}",
        };

        foreach (var search in searches)
        {
            using var page = await GetAsync(staff, $"{CustomersUri}?search={Uri.EscapeDataString(search)}");

            // A phrase with a space is also split into words matched against names and e-mails; the random hex
            // e-mails of other test accounts can contain such short digit groups, so only the phone match is checked.
            if (search.Contains(' ', StringComparison.Ordinal))
            {
                Assert.Contains(customer.Id, Ids(page));
            }
            else
            {
                Assert.Equal([customer.Id], Ids(page));
            }
        }
    }

    [Fact]
    public async Task List_NeverReturnsStaffOrAdministrators()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Hidden{token}");
        await TestAccounts.CreateAsync(factory.Services, Roles.Admin, lastName: $"Hidden{token}");

        using var page = await GetAsync(staff, $"{CustomersUri}?search=Hidden{token}");

        Assert.Empty(Ids(page));
        Assert.Equal(0, page.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_ItemsContainOnlyContactDataAndReservationFigures()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, lastName: $"Shape{token}", phoneNumber: TestAccounts.NewPhoneDigits());

        using var page = await GetAsync(staff, $"{CustomersUri}?search=Shape{token}");

        var item = Assert.Single(page.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(
            ["email", "firstName", "id", "lastName", "lastReservationAt", "outstandingBalance", "phoneNumber", "reservationCount"],
            item.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task List_WithTooLongSearch_Returns400SearchTooLong()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(new Uri($"{CustomersUri}?search={new string('x', 101)}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation.Failed", body.RootElement.GetProperty("code").GetString());
        Assert.Equal(
            ["Identity.SearchTooLong"],
            body.RootElement.GetProperty("codes").GetProperty("search").EnumerateArray().Select(code => code.GetString()));
    }

    [Fact]
    public async Task Get_CustomerWithReservations_ReturnsThemNewestFirstWithPrices()
    {
        using var staff = await SignInStaffAsync();
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);
        var older = new DateTimeOffset(2027, 1, 10, 10, 0, 0, TimeSpan.Zero);
        var newer = new DateTimeOffset(2027, 2, 10, 10, 0, 0, TimeSpan.Zero);
        const decimal dailyRate = 120m;
        var (categoryId, carId) = await InsertCarAsync(dailyRate);
        var olderId = await InsertReservationAsync(customer.Id, carId, categoryId, older, older.AddDays(3), dailyRate);
        var newerId = await InsertReservationAsync(customer.Id, carId, categoryId, newer, newer.AddDays(2), dailyRate);

        using var details = await GetAsync(staff, $"{CustomersUri}/{customer.Id}");

        Assert.Equal(customer.Id, details.RootElement.GetProperty("id").GetInt64());
        Assert.Equal(customer.Email, details.RootElement.GetProperty("email").GetString());
        var reservations = details.RootElement.GetProperty("reservations").EnumerateArray().ToList();
        Assert.Equal([newerId, olderId], reservations.Select(reservation => reservation.GetProperty("id").GetInt64()));
        Assert.All(reservations, reservation => Assert.Equal("Confirmed", reservation.GetProperty("status").GetString()));
        Assert.Equal([2 * dailyRate, 3 * dailyRate], reservations.Select(reservation => reservation.GetProperty("totalPrice").GetDecimal()));
        Assert.Equal(newer, reservations[0].GetProperty("startAt").GetDateTimeOffset());
        Assert.Equal(newer.AddDays(2), reservations[0].GetProperty("endAt").GetDateTimeOffset());
        Assert.False(string.IsNullOrEmpty(reservations[0].GetProperty("number").GetString()));
    }

    [Fact]
    public async Task Get_CustomerWithoutReservations_ReturnsEmptyArray()
    {
        using var staff = await SignInStaffAsync();
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);

        using var details = await GetAsync(staff, $"{CustomersUri}/{customer.Id}");

        Assert.Equal(JsonValueKind.Array, details.RootElement.GetProperty("reservations").ValueKind);
        Assert.Equal(0, details.RootElement.GetProperty("reservations").GetArrayLength());
    }

    [Fact]
    public async Task Get_StaffUserId_Returns404CustomerNotFound()
    {
        using var staff = await SignInStaffAsync();
        var other = await TestAccounts.CreateAsync(factory.Services, Roles.Staff);

        var response = await staff.GetAsync(new Uri($"{CustomersUri}/{other.Id}", UriKind.Relative));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Identity.CustomerNotFound");
    }

    [Fact]
    public async Task Get_UnknownId_Returns404CustomerNotFound()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(new Uri($"{CustomersUri}/{long.MaxValue}", UriKind.Relative));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Identity.CustomerNotFound");
    }

    private static async Task AssertProblemCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }

    private static async Task<JsonDocument> GetAsync(HttpClient client, string uri)
    {
        var response = await client.GetAsync(new Uri(uri, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static long[] Ids(JsonDocument page) =>
        [.. page.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64())];

    /// <summary>Inserts a category, a model and a car with committed SQL, so the API sees them.</summary>
    private async Task<(long CategoryId, long CarId)> InsertCarAsync(decimal dailyRate)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        var name = Guid.NewGuid().ToString("N");

        var categoryId = await ScalarAsync(
            connection,
            "INSERT INTO catalog.categories (name, daily_rate) VALUES (@name, @rate) RETURNING id",
            ("name", $"Category {name}"),
            ("rate", dailyRate));
        var modelId = await ScalarAsync(
            connection,
            """
            WITH make AS (INSERT INTO fleet.makes (name) VALUES (@make) RETURNING id)
            INSERT INTO fleet.models (make_id, name) SELECT id, 'Model' FROM make RETURNING id
            """,
            ("make", $"Make {name}"));
        var carId = await ScalarAsync(
            connection,
            """
            INSERT INTO fleet.cars (registration_number, model_id, category_id, transmission, drivetrain,
                fuel_type, seats, mileage, status)
            VALUES (@registration, @model, @category, 'Manual', 'Fwd', 'Petrol', 5, 0, 'Available')
            RETURNING id
            """,
            ("registration", $"T{name[..10]}"),
            ("model", modelId),
            ("category", categoryId));

        return (categoryId, carId);
    }

    private async Task<long> InsertReservationAsync(
        long customerId,
        long carId,
        long categoryId,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        decimal dailyRate)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();

        return await ScalarAsync(
            connection,
            """
            INSERT INTO reservations.reservations (number, customer_id, car_id, category_id, transmission,
                start_at, end_at, daily_rate, penalty_amount, status, created_at)
            VALUES (@number, @customer, @car, @category, 'Manual', @start, @end, @rate, 0, 'Confirmed', @start)
            RETURNING id
            """,
            ("number", $"R-{TestAccounts.NewToken()}"),
            ("customer", customerId),
            ("car", carId),
            ("category", categoryId),
            ("start", startAt),
            ("end", endAt),
            ("rate", dailyRate));
    }

    private static async Task<long> ScalarAsync(NpgsqlConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (long)(await command.ExecuteScalarAsync())!;
    }

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
