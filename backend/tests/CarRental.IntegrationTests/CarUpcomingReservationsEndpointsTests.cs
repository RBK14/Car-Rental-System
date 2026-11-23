using System.Net;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// Upcoming reservations of a car for the Unavailable warning.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CarUpcomingReservationsEndpointsTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Upcoming_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(UpcomingUri(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upcoming_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(UpcomingUri(1));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Upcoming_UnknownCar_Returns404CarNotFound()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(UpcomingUri(long.MaxValue));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.CarNotFound");
    }

    [Fact]
    public async Task Upcoming_ReturnsActiveReservationsOrderedByStart()
    {
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, firstName: "Ola", lastName: $"CarUp{token}");
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var firstStart = new DateTimeOffset(2043, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var secondStart = firstStart.AddDays(5);
        var firstId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            firstStart, firstStart.AddDays(2), ReservationStatus.Confirmed, customer.Id);
        var secondId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            secondStart, secondStart.AddDays(2), ReservationStatus.PendingPayment, customer.Id);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            firstStart.AddDays(-10), firstStart.AddDays(-8), ReservationStatus.Completed, customer.Id);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(UpcomingUri(car.Id));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = body.RootElement.EnumerateArray().ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal(firstId, items[0].GetProperty("id").GetInt64());
        Assert.Equal(secondId, items[1].GetProperty("id").GetInt64());
        Assert.Equal($"CarUp{token}", items[0].GetProperty("customer").GetProperty("lastName").GetString());
    }

    private static Uri UpcomingUri(long carId) =>
        new($"{ApiEndpoints.StaffPrefix}/cars/{carId}/upcoming-reservations", UriKind.Relative);

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);
        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
