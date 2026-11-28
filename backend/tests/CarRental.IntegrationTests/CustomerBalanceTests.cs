using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// Outstanding balance of customers: the column and the <c>hasBalance</c> filter of the staff customer list, and the
/// balance in <see cref="ICustomerReservations"/> (CRS-118). Every reservation costs 2 days x 129 PLN = 258 PLN.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CustomerBalanceTests(CarRentalApiFactory factory)
{
    private const decimal Price = 258m;

    private static readonly Uri CustomersUri = new($"{ApiEndpoints.StaffPrefix}/customers", UriKind.Relative);

    // Starts the API (migrations, seeding) before a test inserts rows with plain SQL.
    private readonly IServiceProvider _services = factory.Services;

    [Fact]
    public async Task List_CustomerWithoutDebt_ShowsZero()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        var customer = await CreateCustomerAsync($"Clear{token}");
        // Unpaid but not a debt: pending payment, cancelled. Paid in full: completed.
        await InsertReservationAsync(customer, ReservationStatus.PendingPayment);
        await InsertReservationAsync(customer, ReservationStatus.Cancelled);
        await InsertReservationAsync(customer, ReservationStatus.Completed, paid: Price);

        var item = Assert.Single(await ListAsync(staff, $"search=Clear{token}"));

        Assert.Equal(0m, item.GetProperty("outstandingBalance").GetDecimal());
    }

    [Fact]
    public async Task List_CustomerWithOneReservationWithBalance_ShowsItsBalance()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        var customer = await CreateCustomerAsync($"One{token}");
        await InsertReservationAsync(customer, ReservationStatus.Completed, paid: 100m);

        var item = Assert.Single(await ListAsync(staff, $"search=One{token}"));

        Assert.Equal(Price - 100m, item.GetProperty("outstandingBalance").GetDecimal());
    }

    [Fact]
    public async Task List_CustomerWithSeveralReservationsWithBalance_ShowsTheSum()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        var customer = await CreateCustomerAsync($"Many{token}");
        await InsertReservationAsync(customer, ReservationStatus.CarIssued, paid: Price, penalty: 50m);  // 50
        await InsertReservationAsync(customer, ReservationStatus.LateReturn);                            // 258
        await InsertReservationAsync(customer, ReservationStatus.Completed, paid: 58m);                  // 200
        await InsertReservationAsync(customer, ReservationStatus.Completed, paid: Price);                // 0
        await InsertReservationAsync(customer, ReservationStatus.Cancelled);                             // not a debt

        var item = Assert.Single(await ListAsync(staff, $"search=Many{token}"));

        Assert.Equal(508m, item.GetProperty("outstandingBalance").GetDecimal());
        Assert.Equal(5, item.GetProperty("reservationCount").GetInt32());
    }

    [Fact]
    public async Task List_HasBalance_FiltersBeforePaging()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        var owing = await CreateCustomerAsync($"Owe{token}A");
        var alsoOwing = await CreateCustomerAsync($"Owe{token}B");
        var clear = await CreateCustomerAsync($"Owe{token}C");
        var noReservations = await CreateCustomerAsync($"Owe{token}D");
        await InsertReservationAsync(owing, ReservationStatus.Completed);
        await InsertReservationAsync(alsoOwing, ReservationStatus.LateReturn);
        await InsertReservationAsync(alsoOwing, ReservationStatus.CarIssued);
        await InsertReservationAsync(clear, ReservationStatus.Cancelled);

        var withBalance = await GetPageAsync(staff, $"search=Owe{token}&hasBalance=true&pageSize=1&sort=lastName");
        var withoutBalance = await GetPageAsync(staff, $"search=Owe{token}&hasBalance=false");
        var all = await GetPageAsync(staff, $"search=Owe{token}");

        Assert.Equal(2, withBalance.GetProperty("totalCount").GetInt32());
        Assert.Equal([owing], Ids(withBalance));
        Assert.Equal([clear, noReservations], Ids(withoutBalance).Order());
        Assert.Equal(4, all.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_InvalidHasBalance_Returns400()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(new Uri($"{CustomersUri}?hasBalance=maybe", UriKind.Relative));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FindCustomerIdsWithBalance_ReturnsOnlyCustomersWhoOwe()
    {
        var token = TestAccounts.NewToken();
        var owing = await CreateCustomerAsync($"Port{token}A");
        var clear = await CreateCustomerAsync($"Port{token}B");
        await InsertReservationAsync(owing, ReservationStatus.Completed, paid: 1m);
        await InsertReservationAsync(clear, ReservationStatus.Completed, paid: Price);

        await using var scope = _services.CreateAsyncScope();
        var ids = await scope.ServiceProvider.GetRequiredService<ICustomerReservations>()
            .FindCustomerIdsWithBalance()
            .Where(id => id == owing || id == clear)
            .Distinct()
            .ToListAsync();

        Assert.Equal([owing], ids);
    }

    [Fact]
    public async Task Debt_MatchesTheOutstandingBalancesOfTheDashboard()
    {
        using var staff = await SignInStaffAsync();
        var token = TestAccounts.NewToken();
        var customer = await CreateCustomerAsync($"Dash{token}");
        // The dashboard lists at most 50 debts, largest first; a large penalty keeps this one among them.
        var owed = await InsertReservationAsync(customer, ReservationStatus.Completed, paid: 8m, penalty: 90_000m);
        var notOwed = await InsertReservationAsync(customer, ReservationStatus.PendingPayment);

        var response = await staff.GetAsync(new Uri($"{ApiEndpoints.StaffPrefix}/dashboard?limit=50", UriKind.Relative));
        response.EnsureSuccessStatusCode();
        var dashboard = JsonElement.Parse(await response.Content.ReadAsStringAsync());
        var item = Assert.Single(await ListAsync(staff, $"search=Dash{token}"));

        var listed = dashboard.GetProperty("attention").GetProperty("outstandingBalances").GetProperty("items")
            .EnumerateArray().ToDictionary(entry => entry.GetProperty("id").GetInt64(), entry => entry.GetProperty("balance").GetDecimal());
        Assert.Equal(Price + 90_000m - 8m, listed[owed]);
        Assert.False(listed.ContainsKey(notOwed));
        Assert.Equal(listed[owed], item.GetProperty("outstandingBalance").GetDecimal());
    }

    private async Task<long> CreateCustomerAsync(string lastName) =>
        (await TestAccounts.CreateAsync(factory.Services, Roles.Customer, lastName: lastName)).Id;

    /// <summary>A 2-day reservation of a new car at 129 PLN a day, with an optional penalty and one payment.</summary>
    private async Task<long> InsertReservationAsync(
        long customerId,
        ReservationStatus status,
        decimal paid = 0m,
        decimal penalty = 0m)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, status,
            customerId: customerId, penaltyAmount: penalty);

        if (paid > 0m)
        {
            await using var connection = new NpgsqlConnection(factory.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                "INSERT INTO reservations.payments (reservation_id, amount, paid_at) VALUES (@reservation, @amount, @paidAt)",
                connection);
            command.Parameters.AddWithValue("reservation", reservationId);
            command.Parameters.AddWithValue("amount", paid);
            command.Parameters.AddWithValue("paidAt", startAt);
            await command.ExecuteNonQueryAsync();
        }

        return reservationId;
    }

    private static async Task<List<JsonElement>> ListAsync(HttpClient client, string query) =>
        [.. (await GetPageAsync(client, query)).GetProperty("items").EnumerateArray()];

    private static async Task<JsonElement> GetPageAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync(new Uri($"{CustomersUri}?{query}", UriKind.Relative));
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private static long[] Ids(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64())];

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        return client;
    }
}
