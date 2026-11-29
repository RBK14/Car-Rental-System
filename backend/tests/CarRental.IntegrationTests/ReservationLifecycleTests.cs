using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// RT-02: whole lifecycles of a reservation through the API with a controlled clock. After every step the status of the
/// reservation and the status of its car (as staff see it) must agree, and the history must form one chain.
/// Covers UC-06, UC-17, UC-10, UC-11, UC-20 and the alternative paths no-show (RB-16) and cancellation (UC-08, UC-18).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ReservationLifecycleTests(CarRentalApiFactory factory)
{
    private const decimal DailyRate = 129m;

    // 08:00 UTC is 10:00 in Warsaw (CEST), so a rental from 10:00 UTC starts on the same business day.
    private static readonly DateTimeOffset Morning = new(2043, 5, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset StartAt = Morning.AddHours(2);
    private static readonly DateTimeOffset EndAt = StartAt.AddDays(2);

    [Fact]
    public async Task MainPath_BookPayIssueReturn_KeepsReservationAndCarStatusInStep()
    {
        var clock = new FakeTimeProvider(Morning);
        await using var app = WithClock(clock);
        using var customer = await SignInAsync(app, Roles.Customer);
        using var staff = await SignInAsync(app, Roles.Staff);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);

        // UC-06: the new reservation already blocks the car for today.
        var created = await PostAsync(clock, customer, ReservationTestData.ReservationsUri, ReservationTestData.NewCreateBody(car.Id, StartAt, EndAt));
        var id = created.GetProperty("id").GetInt64();
        await AssertStatusesAsync(staff, id, car.Id, "PendingPayment", "Reserved");

        // UC-17: the payment confirms it and settles the balance.
        var paid = await PostAsync(clock, customer, CustomerUri(id, "pay"));
        Assert.Equal(0m, paid.GetProperty("balance").GetDecimal());
        await AssertStatusesAsync(staff, id, car.Id, "Confirmed", "Reserved");

        // UC-10: the car is handed over at the start.
        clock.SetUtcNow(StartAt);
        await PostAsync(clock, staff, StaffUri(id, "issue"), new { mileage = 1_000, energyLevel = 90 });
        await AssertStatusesAsync(staff, id, car.Id, "CarIssued", "Rented");

        // UC-11: returned on time, the car is back in the yard.
        clock.SetUtcNow(EndAt.AddMinutes(-30));
        await PostAsync(clock, staff, StaffUri(id, "return"), new { mileage = 1_350, energyLevel = 70 });
        await AssertStatusesAsync(staff, id, car.Id, "Completed", "Available");

        var details = await GetAsync(customer, CustomerUri(id));
        Assert.Equal(
            ["Created", "Paid", "Issued", "Returned"],
            details.GetProperty("history").EnumerateArray().Select(entry => entry.GetProperty("event").GetString()));
        Assert.Equal(0m, details.GetProperty("balance").GetDecimal());
        await ReservationInvariants.AssertHistoryChainAsync(factory, id);
        Assert.Equal(1, await ReservationInvariants.CountPaymentsAsync(factory, id));
    }

    [Fact]
    public async Task LatePath_MarkLateExtendWithPenaltyTopUpLateAgainReturn_KeepsStatusesInStep()
    {
        var clock = new FakeTimeProvider(Morning);
        await using var app = WithClock(clock);
        using var customer = await SignInAsync(app, Roles.Customer);
        using var staff = await SignInAsync(app, Roles.Staff);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var id = (await PostAsync(clock, customer, ReservationTestData.ReservationsUri, ReservationTestData.NewCreateBody(car.Id, StartAt, EndAt)))
            .GetProperty("id").GetInt64();
        await PostAsync(clock, customer, CustomerUri(id, "pay"));
        clock.SetUtcNow(StartAt);
        await PostAsync(clock, staff, StaffUri(id, "issue"), new { mileage = 1_000, energyLevel = 90 });

        // Overdue: the car already shows a late return before staff mark the reservation (RB-27).
        clock.SetUtcNow(EndAt.AddHours(2));
        await AssertStatusesAsync(staff, id, car.Id, "CarIssued", "LateReturn");
        await PostAsync(clock, staff, StaffUri(id, "mark-late"));
        await AssertStatusesAsync(staff, id, car.Id, "LateReturn", "LateReturn");

        // UC-20: two more days and a penalty bring it back to "car issued" with a balance to pay (RB-17, RB-29, RB-31).
        var newEnd = EndAt.AddDays(2);
        var extended = await PostAsync(clock,
            staff,
            StaffUri(id, "extend"),
            new { endAt = newEnd, penaltyAmount = 50m, penaltyReason = "Late return" });
        Assert.Equal((2 * DailyRate) + 50m, extended.GetProperty("balance").GetDecimal());
        await AssertStatusesAsync(staff, id, car.Id, "CarIssued", "Rented");

        // UC-17 A4: the top-up settles the balance and keeps the status.
        clock.Advance(TimeSpan.FromMinutes(5));
        var toppedUp = await PostAsync(clock, customer, CustomerUri(id, "pay"));
        Assert.Equal(0m, toppedUp.GetProperty("balance").GetDecimal());
        await AssertStatusesAsync(staff, id, car.Id, "CarIssued", "Rented");

        // RB-31: late again after the new end, then returned from "late return" (UC-11 A1).
        clock.SetUtcNow(newEnd.AddHours(1));
        await PostAsync(clock, staff, StaffUri(id, "mark-late"));
        await AssertStatusesAsync(staff, id, car.Id, "LateReturn", "LateReturn");
        await PostAsync(clock, staff, StaffUri(id, "return"), new { mileage = 1_900, energyLevel = 30 });
        await AssertStatusesAsync(staff, id, car.Id, "Completed", "Available");

        await ReservationInvariants.AssertHistoryChainAsync(factory, id);
        Assert.Equal(2, await ReservationInvariants.CountPaymentsAsync(factory, id));
    }

    [Fact]
    public async Task NoShow_FreesTheCarForTheRestOfThePeriod()
    {
        var clock = new FakeTimeProvider(Morning);
        await using var app = WithClock(clock);
        using var customer = await SignInAsync(app, Roles.Customer);
        using var staff = await SignInAsync(app, Roles.Staff);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var id = (await PostAsync(clock, customer, ReservationTestData.ReservationsUri, ReservationTestData.NewCreateBody(car.Id, StartAt, EndAt)))
            .GetProperty("id").GetInt64();
        await PostAsync(clock, customer, CustomerUri(id, "pay"));

        // RB-16: one hour after the planned start.
        clock.SetUtcNow(StartAt.AddHours(1));
        await PostAsync(clock, staff, StaffUri(id, "mark-no-show"));

        await AssertStatusesAsync(staff, id, car.Id, "NoShow", "Available");
        Assert.True(await IsOfferedAsync(customer, car, StartAt.AddHours(2), EndAt));
        await ReservationInvariants.AssertHistoryChainAsync(factory, id);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Staff)]
    public async Task Cancel_PaidReservation_FreesThePeriodAndKeepsThePayment(string cancelledBy)
    {
        var clock = new FakeTimeProvider(Morning);
        await using var app = WithClock(clock);
        using var customer = await SignInAsync(app, Roles.Customer);
        using var staff = await SignInAsync(app, Roles.Staff);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var id = (await PostAsync(clock, customer, ReservationTestData.ReservationsUri, ReservationTestData.NewCreateBody(car.Id, StartAt, EndAt)))
            .GetProperty("id").GetInt64();
        await PostAsync(clock, customer, CustomerUri(id, "pay"));
        Assert.False(await IsOfferedAsync(customer, car, StartAt, EndAt));

        await PostAsync(clock,
            cancelledBy == Roles.Customer ? customer : staff,
            cancelledBy == Roles.Customer ? CustomerUri(id, "cancel") : StaffUri(id, "cancel"));

        // RB-23: no refund, the payment stays; the period is free again (UC-08, UC-18).
        await AssertStatusesAsync(staff, id, car.Id, "Cancelled", "Available");
        Assert.True(await IsOfferedAsync(customer, car, StartAt, EndAt));
        Assert.Equal(1, await ReservationInvariants.CountPaymentsAsync(factory, id));
        var details = await GetAsync(staff, StaffUri(id));
        Assert.Single(details.GetProperty("payments").EnumerateArray());
        await ReservationInvariants.AssertHistoryChainAsync(factory, id);
    }

    [Fact]
    public async Task ReturnNeedingService_LeavesTheCarUnavailableAndOutOfTheOffer()
    {
        var clock = new FakeTimeProvider(Morning);
        await using var app = WithClock(clock);
        using var customer = await SignInAsync(app, Roles.Customer);
        using var staff = await SignInAsync(app, Roles.Staff);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var id = (await PostAsync(clock, customer, ReservationTestData.ReservationsUri, ReservationTestData.NewCreateBody(car.Id, StartAt, EndAt)))
            .GetProperty("id").GetInt64();
        await PostAsync(clock, customer, CustomerUri(id, "pay"));
        clock.SetUtcNow(StartAt);
        await PostAsync(clock, staff, StaffUri(id, "issue"), new { mileage = 100, energyLevel = 90 });

        clock.SetUtcNow(EndAt.AddMinutes(-10));
        await PostAsync(clock, staff, StaffUri(id, "return"), new { mileage = 300, energyLevel = 40, requiresService = true });

        // UC-11 A2, RB-11: the car is not offered until staff make it available again.
        await AssertStatusesAsync(staff, id, car.Id, "Completed", "Unavailable");
        Assert.False(await IsOfferedAsync(customer, car, EndAt.AddDays(1), EndAt.AddDays(2)));
    }

    [Fact]
    public async Task UnpaidReservation_DoesNotExpireAndKeepsBlockingThePeriod()
    {
        // WF-08.4, RB-21: a month later the unpaid reservation still holds the car.
        var clock = new FakeTimeProvider(Morning);
        await using var app = WithClock(clock);
        using var customer = await SignInAsync(app, Roles.Customer);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var startAt = StartAt.AddDays(60);
        var endAt = startAt.AddDays(2);
        var id = (await PostAsync(clock, customer, ReservationTestData.ReservationsUri, ReservationTestData.NewCreateBody(car.Id, startAt, endAt)))
            .GetProperty("id").GetInt64();

        clock.Advance(TimeSpan.FromDays(30));

        // Signed in after the month: sessions themselves expire after 14 days without activity.
        using var other = await SignInAsync(app, Roles.Customer);
        using var staff = await SignInAsync(app, Roles.Staff);

        var reservation = await GetAsync(staff, StaffUri(id));
        Assert.Equal("PendingPayment", reservation.GetProperty("status").GetString());
        Assert.False(await IsOfferedAsync(other, car, startAt, endAt));
        var second = await other.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));
        await ReservationTestData.AssertProblemCodeAsync(second, HttpStatusCode.Conflict, "Reservations.Overlap");
    }

    [Fact]
    public async Task StaffCancel_AlreadyCancelled_IsRefusedAndRecordedOnce()
    {
        // UC-18 A1: the second cancellation changes nothing.
        var clock = new FakeTimeProvider(Morning);
        await using var app = WithClock(clock);
        using var customer = await SignInAsync(app, Roles.Customer);
        using var staff = await SignInAsync(app, Roles.Staff);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var id = (await PostAsync(clock, customer, ReservationTestData.ReservationsUri, ReservationTestData.NewCreateBody(car.Id, StartAt, EndAt)))
            .GetProperty("id").GetInt64();
        await PostAsync(clock, staff, StaffUri(id, "cancel"));

        var again = await staff.PostAsync(StaffUri(id, "cancel"), content: null);

        await ReservationTestData.AssertProblemCodeAsync(again, HttpStatusCode.Conflict, "Reservations.CannotCancel");
        var history = (await GetAsync(staff, StaffUri(id))).GetProperty("history").EnumerateArray();
        Assert.Single(history, entry => entry.GetProperty("event").GetString() == "Cancelled");
        await ReservationInvariants.AssertHistoryChainAsync(factory, id);
    }

    /// <summary>The reservation and its car tell the same story: the stored and the derived status.</summary>
    private static async Task AssertStatusesAsync(
        HttpClient staff,
        long reservationId,
        long carId,
        string reservationStatus,
        string carStatus)
    {
        var reservation = await GetAsync(staff, StaffUri(reservationId));
        var car = await GetAsync(staff, new Uri($"{ApiEndpoints.StaffPrefix}/cars/{carId}", UriKind.Relative));

        Assert.Equal(reservationStatus, reservation.GetProperty("status").GetString());
        Assert.Equal(carStatus, car.GetProperty("currentStatus").GetString());
    }

    private static async Task<bool> IsOfferedAsync(
        HttpClient client,
        ReservationTestData.SeededCar car,
        DateTimeOffset from,
        DateTimeOffset to)
    {
        var page = await GetAsync(client, new Uri(
            $"{ApiEndpoints.CatalogPrefix}/cars?categoryId={car.CategoryId}&from={Format(from)}&to={Format(to)}",
            UriKind.Relative));

        return page.GetProperty("items").EnumerateArray().Any(item => item.GetProperty("id").GetInt64() == car.Id);
    }

    private static string Format(DateTimeOffset value) =>
        Uri.EscapeDataString(value.ToString("O", System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>
    /// Sends an operation one second after the previous one. The fake clock does not move by itself, and two history
    /// entries of one reservation cannot share a timestamp (unique <c>(reservation_id, changed_at)</c>).
    /// </summary>
    private static async Task<JsonElement> PostAsync(FakeTimeProvider clock, HttpClient client, Uri uri, object? body = null)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        var response = body is null ? await client.PostAsync(uri, content: null) : await client.PostAsJsonAsync(uri, body);
        Assert.True(
            response.IsSuccessStatusCode,
            $"POST {uri} returned {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        var text = await response.Content.ReadAsStringAsync();
        return string.IsNullOrEmpty(text) ? default : JsonElement.Parse(text);
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, Uri uri)
    {
        var response = await client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private static Uri CustomerUri(long id, string? action = null) =>
        new($"{ApiEndpoints.CustomerReservationsPrefix}/{id}{(action is null ? string.Empty : "/" + action)}", UriKind.Relative);

    private static Uri StaffUri(long id, string? action = null) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}{(action is null ? string.Empty : "/" + action)}", UriKind.Relative);

    private static async Task<HttpClient> SignInAsync(WebApplicationFactory<Program> app, string role)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await TestUsers.SignInAsync(client, app.Services, role);

        return client;
    }

    private WebApplicationFactory<Program> WithClock(FakeTimeProvider clock) =>
        factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));
}
