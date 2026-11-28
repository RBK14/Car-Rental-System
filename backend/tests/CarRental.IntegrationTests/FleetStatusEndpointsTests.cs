using System.Net;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// Current car status in the staff car list and details, and the fleet summary tiles (CRS-111).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class FleetStatusEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri CarsUri = new($"{ApiEndpoints.StaffPrefix}/cars", UriKind.Relative);
    private static readonly Uri SummaryUri = new($"{ApiEndpoints.StaffPrefix}/cars/summary", UriKind.Relative);
    private static readonly Uri DashboardUri = new($"{ApiEndpoints.StaffPrefix}/dashboard", UriKind.Relative);

    // 12:00 UTC is 13:00 in Warsaw (CET), so the business day ends at 23:00 UTC, an hour before the UTC day does.
    private static readonly DateTimeOffset Now = new(2042, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset EndOfBusinessDay = new(2042, 3, 10, 23, 0, 0, TimeSpan.Zero);

    // The five statuses whose counts add up to the total; inService is a part of unavailable.
    private static readonly string[] StatusFields = ["available", "reserved", "rented", "lateReturn", "unavailable"];

    [Fact]
    public async Task Summary_WithoutSession_Returns401()
    {
        using var client = CreateClient(factory);

        var response = await client.GetAsync(SummaryUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Summary_ForCustomer_Returns403()
    {
        using var client = CreateClient(factory);
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(SummaryUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Summary_CountsEachCarByItsCurrentStatus()
    {
        await using var timed = WithClock();
        using var staff = await SignInStaffAsync(timed);
        var before = await GetJsonAsync(staff, SummaryUri);

        await InsertCarAsync(Scenario.Available);
        await InsertCarAsync(Scenario.ReservedToday);
        await InsertCarAsync(Scenario.ReservedTomorrow);
        await InsertCarAsync(Scenario.Rented);
        await InsertCarAsync(Scenario.OverdueIssued);
        await InsertCarAsync(Scenario.MarkedLate);
        await InsertCarAsync(Scenario.InService);
        await InsertCarAsync(Scenario.UnavailableForOtherReason);
        await InsertCarAsync(Scenario.UnavailableWithReservationToday);
        await InsertCarAsync(Scenario.Retired);

        var after = await GetJsonAsync(staff, SummaryUri);

        Assert.Equal(9, Delta("total"));
        Assert.Equal(2, Delta("available"));
        Assert.Equal(1, Delta("reserved"));
        Assert.Equal(1, Delta("rented"));
        Assert.Equal(2, Delta("lateReturn"));
        Assert.Equal(3, Delta("unavailable"));
        Assert.Equal(1, Delta("inService"));
        Assert.Equal(after.GetProperty("total").GetInt32(), StatusFields.Sum(field => after.GetProperty(field).GetInt32()));

        int Delta(string field) => after.GetProperty(field).GetInt32() - before.GetProperty(field).GetInt32();
    }

    [Fact]
    public async Task Summary_EqualsTheFleetOfTheDashboard()
    {
        await using var timed = WithClock();
        using var staff = await SignInStaffAsync(timed);
        await InsertCarAsync(Scenario.ReservedToday);
        await InsertCarAsync(Scenario.InService);

        var summary = await GetJsonAsync(staff, SummaryUri);
        var dashboard = await GetJsonAsync(staff, DashboardUri);

        Assert.Equal(dashboard.GetProperty("fleet").GetRawText(), summary.GetRawText());
    }

    [Theory]
    [InlineData(Scenario.Available, "Available", "Available")]
    [InlineData(Scenario.ReservedToday, "Available", "Reserved")]
    [InlineData(Scenario.ReservedTomorrow, "Available", "Available")]
    [InlineData(Scenario.Rented, "Available", "Rented")]
    [InlineData(Scenario.OverdueIssued, "Available", "LateReturn")]
    [InlineData(Scenario.MarkedLate, "Available", "LateReturn")]
    [InlineData(Scenario.InService, "Unavailable", "Unavailable")]
    [InlineData(Scenario.UnavailableWithReservationToday, "Unavailable", "Unavailable")]
    [InlineData(Scenario.Retired, "Retired", "Retired")]
    public async Task Details_ShowTheStoredAndTheCurrentStatus(Scenario scenario, string status, string currentStatus)
    {
        await using var timed = WithClock();
        using var staff = await SignInStaffAsync(timed);
        var car = await InsertCarAsync(scenario);

        var details = await GetJsonAsync(staff, new Uri($"{CarsUri}/{car.Id}", UriKind.Relative));

        Assert.Equal(status, details.GetProperty("status").GetString());
        Assert.Equal(currentStatus, details.GetProperty("currentStatus").GetString());
    }

    [Fact]
    public async Task List_ShowsTheCurrentStatusOfEveryCarOnThePage()
    {
        await using var timed = WithClock();
        using var staff = await SignInStaffAsync(timed);
        var reserved = await InsertCarAsync(Scenario.ReservedToday);
        var rented = await InsertCarAsync(Scenario.Rented, reserved.CategoryId);
        var available = await InsertCarAsync(Scenario.Available, reserved.CategoryId);

        var page = await GetJsonAsync(staff, new Uri($"{CarsUri}?categoryId={reserved.CategoryId}", UriKind.Relative));

        var statuses = page.GetProperty("items").EnumerateArray().ToDictionary(
            item => item.GetProperty("id").GetInt64(),
            item => item.GetProperty("currentStatus").GetString());
        Assert.Equal("Reserved", statuses[reserved.Id]);
        Assert.Equal("Rented", statuses[rented.Id]);
        Assert.Equal("Available", statuses[available.Id]);
    }

    [Fact]
    public async Task ChangeStatus_ReturnsTheCurrentStatus()
    {
        await using var timed = WithClock();
        using var staff = await SignInStaffAsync(timed);
        var car = await InsertCarAsync(Scenario.ReservedToday);

        var response = await staff.PutAsync(
            new Uri($"{CarsUri}/{car.Id}/status", UriKind.Relative),
            JsonContent("""{ "status": "Unavailable", "reason": "Damage" }"""));

        response.EnsureSuccessStatusCode();
        var body = JsonElement.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Unavailable", body.GetProperty("currentStatus").GetString());
    }

    public enum Scenario
    {
        Available,
        ReservedToday,
        ReservedTomorrow,
        Rented,
        OverdueIssued,
        MarkedLate,
        InService,
        UnavailableForOtherReason,
        UnavailableWithReservationToday,
        Retired,
    }

    /// <summary>A new car (in a new category unless one is given) in the state of the scenario at <see cref="Now"/>.</summary>
    private async Task<ReservationTestData.SeededCar> InsertCarAsync(Scenario scenario, long? categoryId = null)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);

        switch (scenario)
        {
            case Scenario.ReservedToday:
            case Scenario.UnavailableWithReservationToday:
                // Starts at 23:30 Warsaw time: still today in the business zone.
                await ReserveAsync(car, EndOfBusinessDay.AddMinutes(-30), EndOfBusinessDay.AddDays(2), ReservationStatus.Confirmed);
                break;
            case Scenario.ReservedTomorrow:
                // Starts at 00:30 Warsaw time the next day, although it is still the same day in UTC.
                await ReserveAsync(car, EndOfBusinessDay.AddMinutes(30), EndOfBusinessDay.AddDays(2), ReservationStatus.Confirmed);
                break;
            case Scenario.Rented:
                await ReserveAsync(car, Now.AddDays(-1), Now.AddDays(2), ReservationStatus.CarIssued);
                break;
            case Scenario.OverdueIssued:
                await ReserveAsync(car, Now.AddDays(-3), Now.AddHours(-1), ReservationStatus.CarIssued);
                break;
            case Scenario.MarkedLate:
                await ReserveAsync(car, Now.AddDays(-3), Now.AddDays(-1), ReservationStatus.LateReturn);
                break;
        }

        switch (scenario)
        {
            case Scenario.InService:
                // The helper writes the reason "Service".
                await ReservationTestData.SetCarStatusAsync(factory, car.Id, CarStatus.Unavailable);
                break;
            case Scenario.UnavailableForOtherReason:
            case Scenario.UnavailableWithReservationToday:
                await SetUnavailableAsync(car.Id, "Damage");
                break;
            case Scenario.Retired:
                await ReservationTestData.SetCarStatusAsync(factory, car.Id, CarStatus.Retired);
                break;
        }

        return car;
    }

    private Task<long> ReserveAsync(
        ReservationTestData.SeededCar car,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        ReservationStatus status) =>
        ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, status);

    private async Task SetUnavailableAsync(long carId, string reason)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "UPDATE fleet.cars SET status = 'Unavailable', unavailable_reason = @reason WHERE id = @id",
            connection);
        command.Parameters.AddWithValue("reason", reason);
        command.Parameters.AddWithValue("id", carId);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, Uri uri)
    {
        var response = await client.GetAsync(uri);
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private static StringContent JsonContent(string json) =>
        new(json, System.Text.Encoding.UTF8, "application/json");

    private static async Task<HttpClient> SignInStaffAsync(WebApplicationFactory<Program> timed)
    {
        var client = CreateClient(timed);
        await TestUsers.SignInAsync(client, timed.Services, Roles.Staff);

        return client;
    }

    private WebApplicationFactory<Program> WithClock() =>
        factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            }));

    private static HttpClient CreateClient(WebApplicationFactory<Program> app) =>
        app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
