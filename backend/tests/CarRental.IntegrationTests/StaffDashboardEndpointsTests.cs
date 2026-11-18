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
/// Staff dashboard endpoint: day window sections, fleet snapshot and attention lists.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class StaffDashboardEndpointsTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Dashboard_WithoutSession_Returns401()
    {
        using var client = CreateClient();
        var day = new DateTimeOffset(2041, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var response = await client.GetAsync(DashboardUri(day, day.AddDays(1)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);
        var day = new DateTimeOffset(2041, 1, 2, 0, 0, 0, TimeSpan.Zero);

        var response = await client.GetAsync(DashboardUri(day, day.AddDays(1)));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_MissingFrom_Returns400DateRangeRequired()
    {
        using var staff = await SignInStaffAsync();
        var to = Uri.EscapeDataString(new DateTimeOffset(2041, 1, 3, 0, 0, 0, TimeSpan.Zero).ToString("O"));

        var response = await staff.GetAsync(
            new Uri($"{ApiEndpoints.StaffPrefix}/dashboard?to={to}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_RangeOver48Hours_Returns400DateRangeTooLong()
    {
        using var staff = await SignInStaffAsync();
        var from = new DateTimeOffset(2041, 1, 4, 0, 0, 0, TimeSpan.Zero);

        var response = await staff.GetAsync(DashboardUri(from, from.AddHours(49)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_LimitOutOfRange_Returns400InvalidLimit()
    {
        using var staff = await SignInStaffAsync();
        var day = new DateTimeOffset(2041, 1, 5, 0, 0, 0, TimeSpan.Zero);

        var response = await staff.GetAsync(DashboardUri(day, day.AddDays(1), limit: 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_ReturnsPickupsReturnsAndActiveRentalsForTheDay()
    {
        var day = new DateTimeOffset(2041, 6, 10, 0, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(day.AddHours(12));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var pickupCar = await ReservationTestData.InsertAvailableCarAsync(factory);
        var pickupId = await ReservationTestData.InsertReservationAsync(
            factory, pickupCar.Id, pickupCar.CategoryId, pickupCar.Transmission.ToString(),
            day.AddHours(14), day.AddHours(14).AddDays(2), ReservationStatus.Confirmed);

        var returnCar = await ReservationTestData.InsertAvailableCarAsync(factory);
        var returnId = await ReservationTestData.InsertReservationAsync(
            factory, returnCar.Id, returnCar.CategoryId, returnCar.Transmission.ToString(),
            day.AddDays(-1), day.AddHours(16), ReservationStatus.CarIssued);

        var lateCar = await ReservationTestData.InsertAvailableCarAsync(factory);
        var lateId = await ReservationTestData.InsertReservationAsync(
            factory, lateCar.Id, lateCar.CategoryId, lateCar.Transmission.ToString(),
            day.AddDays(-5), day.AddHours(-2), ReservationStatus.LateReturn);

        var response = await staff.GetAsync(DashboardUri(day, day.AddDays(1), limit: 5));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Contains(
            body.RootElement.GetProperty("pickups").GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == pickupId);
        Assert.Contains(
            body.RootElement.GetProperty("returns").GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == returnId);
        Assert.Contains(
            body.RootElement.GetProperty("activeRentals").GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == returnId);
        Assert.Contains(
            body.RootElement.GetProperty("attention").GetProperty("lateReturns").GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == lateId);
        Assert.True(body.RootElement.GetProperty("fleet").GetProperty("total").GetInt32() >= 3);
    }

    [Fact]
    public async Task Dashboard_Limit_CapsListLength()
    {
        var day = new DateTimeOffset(2041, 7, 1, 0, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(day.AddHours(8));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        for (var index = 0; index < 3; index++)
        {
            var car = await ReservationTestData.InsertAvailableCarAsync(factory);
            await ReservationTestData.InsertReservationAsync(
                factory, car.Id, car.CategoryId, car.Transmission.ToString(),
                day.AddHours(10 + index), day.AddHours(10 + index).AddDays(1), ReservationStatus.PendingPayment);
        }

        var response = await staff.GetAsync(DashboardUri(day, day.AddDays(1), limit: 1));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("pickups").GetProperty("count").GetInt32() >= 3);
        Assert.Equal(1, body.RootElement.GetProperty("pickups").GetProperty("items").GetArrayLength());
        Assert.Equal(
            1,
            body.RootElement.GetProperty("attention").GetProperty("pendingPayments").GetProperty("items")
                .GetArrayLength());
    }

    private static Uri DashboardUri(DateTimeOffset from, DateTimeOffset to, int? limit = null)
    {
        var uri = $"{ApiEndpoints.StaffPrefix}/dashboard"
            + $"?from={Uri.EscapeDataString(from.ToString("O"))}"
            + $"&to={Uri.EscapeDataString(to.ToString("O"))}";
        if (limit is { } value)
        {
            uri += $"&limit={value}";
        }

        return new Uri(uri, UriKind.Relative);
    }

    private async Task<HttpClient> SignInStaffAsync(WebApplicationFactory<Program>? timed = null)
    {
        var client = timed is null ? CreateClient() : timed.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(client, (timed ?? factory).Services, Roles.Staff);
        return client;
    }

    private WebApplicationFactory<Program> WithClock(FakeTimeProvider clock) =>
        factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
