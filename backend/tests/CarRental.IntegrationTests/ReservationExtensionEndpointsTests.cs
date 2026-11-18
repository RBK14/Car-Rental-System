using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// Staff term extension endpoint (RB-17, RB-31).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ReservationExtensionEndpointsTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Extend_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync(
            ExtendUri(1),
            new { endAt = DateTimeOffset.UtcNow.AddDays(1) });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Extend_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.PostAsJsonAsync(
            ExtendUri(1),
            new { endAt = DateTimeOffset.UtcNow.AddDays(1) });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Extend_FromLateReturn_SetsCarIssuedAndRecalculatesPrice()
    {
        var startAt = new DateTimeOffset(2033, 5, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var newEnd = endAt.AddDays(1);
        var clock = new FakeTimeProvider(endAt.AddHours(1));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt,
            ReservationStatus.LateReturn, dailyRate: 100m);

        var response = await staff.PostAsJsonAsync(ExtendUri(reservationId), new { endAt = newEnd });

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("CarIssued", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(newEnd, body.RootElement.GetProperty("endAt").GetDateTimeOffset());
        Assert.Equal(3, body.RootElement.GetProperty("days").GetInt32());
        Assert.Equal(300m, body.RootElement.GetProperty("totalPrice").GetDecimal());
        Assert.Equal(300m, body.RootElement.GetProperty("balance").GetDecimal());
        var history = Assert.Single(body.RootElement.GetProperty("history").EnumerateArray()
, entry => entry.GetProperty("event").GetString() == "TermExtended");
        Assert.Equal(endAt, history.GetProperty("oldEndAt").GetDateTimeOffset());
        Assert.Equal(newEnd, history.GetProperty("newEndAt").GetDateTimeOffset());
        Assert.Equal(JsonValueKind.Null, history.GetProperty("penaltyAmount").ValueKind);
    }

    [Fact]
    public async Task Extend_WithPenalty_AddsPenaltyAndUpdatesBalance()
    {
        var startAt = new DateTimeOffset(2033, 6, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var newEnd = endAt.AddDays(1);
        var clock = new FakeTimeProvider(endAt.AddHours(1));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt,
            ReservationStatus.LateReturn, dailyRate: 100m);

        var response = await staff.PostAsJsonAsync(
            ExtendUri(reservationId),
            new { endAt = newEnd, penaltyAmount = 40m, penaltyReason = "Late return fee" });

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(40m, body.RootElement.GetProperty("penaltyAmount").GetDecimal());
        Assert.Equal("Late return fee", body.RootElement.GetProperty("penaltyReason").GetString());
        Assert.Equal(340m, body.RootElement.GetProperty("balance").GetDecimal());
        var history = Assert.Single(body.RootElement.GetProperty("history").EnumerateArray()
, entry => entry.GetProperty("event").GetString() == "TermExtended");
        Assert.Equal(40m, history.GetProperty("penaltyAmount").GetDecimal());
        Assert.Equal("Late return fee", history.GetProperty("penaltyReason").GetString());
    }

    [Fact]
    public async Task Extend_FromConfirmed_Returns409CannotExtendTerm()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ExtendUri(reservationId), new { endAt = endAt.AddDays(1) });

        await ReservationTestData.AssertProblemCodeAsync(
            response, HttpStatusCode.Conflict, "Reservations.CannotExtendTerm");
    }

    [Fact]
    public async Task Extend_WhenShortening_Returns409TermShorteningNotAllowed()
    {
        var startAt = new DateTimeOffset(2033, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(endAt.AddHours(1));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.LateReturn);

        var response = await staff.PostAsJsonAsync(ExtendUri(reservationId), new { endAt });

        await ReservationTestData.AssertProblemCodeAsync(
            response, HttpStatusCode.Conflict, "Reservations.TermShorteningNotAllowed");
    }

    [Fact]
    public async Task Extend_WhenNewEndInPast_Returns409ExtendedEndInPast()
    {
        var startAt = new DateTimeOffset(2033, 8, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(endAt.AddDays(3));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.LateReturn);

        var response = await staff.PostAsJsonAsync(ExtendUri(reservationId), new { endAt = endAt.AddDays(1) });

        await ReservationTestData.AssertProblemCodeAsync(
            response, HttpStatusCode.Conflict, "Reservations.ExtendedEndInPast");
    }

    [Fact]
    public async Task Extend_WhenOverlapsNextReservation_Returns409Overlap()
    {
        var startAt = new DateTimeOffset(2033, 9, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var nextStart = endAt;
        var clock = new FakeTimeProvider(endAt.AddHours(1));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.LateReturn);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            nextStart, nextStart.AddDays(2), ReservationStatus.Confirmed);

        var response = await staff.PostAsJsonAsync(ExtendUri(reservationId), new { endAt = endAt.AddDays(1) });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.Overlap");
    }

    [Fact]
    public async Task Extend_UnknownId_Returns404()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.PostAsJsonAsync(
            ExtendUri(long.MaxValue),
            new { endAt = DateTimeOffset.UtcNow.AddDays(1) });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    [Fact]
    public async Task Extend_MissingEndAt_Returns400()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.PostAsJsonAsync(ExtendUri(1), new { penaltyAmount = 10m, penaltyReason = "x" });

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Contains("Reservations.EndAtRequired", codes["endAt"]);
    }

    private static Uri ExtendUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/extend", UriKind.Relative);

    private WebApplicationFactory<Program> WithClock(FakeTimeProvider clock) =>
        factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));

    private async Task<HttpClient> SignInStaffAsync(WebApplicationFactory<Program>? timed = null)
    {
        var client = (timed ?? factory).CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(client, (timed ?? factory).Services, Roles.Staff);
        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
