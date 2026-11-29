using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// RT-01: concurrent operations on one car or one reservation on a real PostgreSQL. Whatever the order the requests are
/// served in, the stored state must stay valid: one active reservation per car and period (RB-01, RB-04), one rental
/// in progress per car (RB-26), at most one payment for one "Pay" and a consistent status history (RB-19, RB-20).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ReservationConcurrencyTests(CarRentalApiFactory factory)
{
    private const int Customers = 10;

    // Starts the API (migrations, seeding) before a test inserts rows with plain SQL, also when this class runs alone.
    private readonly IServiceProvider _services = factory.Services;

    [Fact]
    public async Task Create_ManyCustomersBookTheSameCarAtOnce_ExactlyOneSucceeds()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var clients = await Task.WhenAll(Enumerable.Range(0, Customers).Select(_ => SignInAsync(Roles.Customer)));

        var responses = await Task.WhenAll(clients.Select(client => client.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(
            responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Equal(1, await ReservationInvariants.CountActiveReservationsOfCarAsync(factory, car.Id));
        DisposeAll(clients);
    }

    [Fact]
    public async Task Create_PartlyOverlappingTermsAtOnce_ExactlyOneSucceeds()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, _) = ReservationTestData.NewTerm();
        using var first = await SignInAsync(Roles.Customer);
        using var second = await SignInAsync(Roles.Customer);

        // Day 1-3 and day 2-4: different terms, but they share day 2.
        var responses = await Task.WhenAll(
            first.PostAsJsonAsync(
                ReservationTestData.ReservationsUri,
                ReservationTestData.NewCreateBody(car.Id, startAt, startAt.AddDays(2))),
            second.PostAsJsonAsync(
                ReservationTestData.ReservationsUri,
                ReservationTestData.NewCreateBody(car.Id, startAt.AddDays(1), startAt.AddDays(3))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        await ReservationTestData.AssertProblemCodeAsync(conflict, HttpStatusCode.Conflict, "Reservations.Overlap");
        Assert.Equal(1, await ReservationInvariants.CountActiveReservationsOfCarAsync(factory, car.Id));
    }

    [Fact]
    public async Task PayAndCancelAtOnce_LeaveAConsistentReservation()
    {
        using var customer = await SignInAsync(Roles.Customer);
        var reservationId = await CreatePendingAsync(customer);

        var responses = await Task.WhenAll(
            customer.PostAsync(CustomerUri(reservationId, "pay"), content: null),
            customer.PostAsync(CustomerUri(reservationId, "cancel"), content: null));

        // Paid first: the confirmed reservation can still be cancelled, the payment stays (RB-23).
        // Cancelled first: the payment is refused (RB-08, CannotPay).
        Assert.DoesNotContain(responses, response => (int)response.StatusCode >= 500);
        var status = await ReservationInvariants.GetStatusAsync(factory, reservationId);
        Assert.Contains(status, new[] { ReservationStatus.Confirmed, ReservationStatus.Cancelled });
        Assert.InRange(await ReservationInvariants.CountPaymentsAsync(factory, reservationId), 0, 1);
        await ReservationInvariants.AssertHistoryChainAsync(factory, reservationId);
    }

    [Fact]
    public async Task CustomerAndStaffCancelAtOnce_CancelOnce()
    {
        using var customer = await SignInAsync(Roles.Customer);
        using var staff = await SignInAsync(Roles.Staff);
        var reservationId = await CreatePendingAsync(customer);

        var responses = await Task.WhenAll(
            customer.PostAsync(CustomerUri(reservationId, "cancel"), content: null),
            staff.PostAsync(StaffUri(reservationId, "cancel"), content: null));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var refused = Assert.Single(responses, response => response.StatusCode != HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(ReservationStatus.Cancelled, await ReservationInvariants.GetStatusAsync(factory, reservationId));
        await ReservationInvariants.AssertHistoryChainAsync(factory, reservationId);
    }

    [Fact]
    public async Task IssueTwoReservationsOfOneCarAtOnce_IssuesOnlyOne()
    {
        using var staff = await SignInAsync(Roles.Staff);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var firstId = await InsertConfirmedAsync(car, startAt, endAt);
        var secondId = await InsertConfirmedAsync(car, endAt.AddDays(1), endAt.AddDays(3));

        var responses = await Task.WhenAll(
            staff.PostAsJsonAsync(StaffUri(firstId, "issue"), new { mileage = 100, energyLevel = 80 }),
            staff.PostAsJsonAsync(StaffUri(secondId, "issue"), new { mileage = 100, energyLevel = 80 }));

        // RB-26: the car can be at one customer only.
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var refused = Assert.Single(responses, response => response.StatusCode != HttpStatusCode.OK);
        await ReservationTestData.AssertProblemCodeAsync(refused, HttpStatusCode.Conflict, "Reservations.CarStillRented");
        Assert.Equal(1, await ReservationInvariants.CountRentalsInProgressOfCarAsync(factory, car.Id));
    }

    [Fact]
    public async Task ReplaceCarAndBookTheReplacementAtOnce_OnlyOneGetsTheCar()
    {
        using var staff = await SignInAsync(Roles.Staff);
        using var customer = await SignInAsync(Roles.Customer);
        var original = await ReservationTestData.InsertAvailableCarAsync(factory);
        var replacement = await ReservationTestData.InsertAvailableCarAsync(factory, original.CategoryId);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await InsertConfirmedAsync(original, startAt, endAt);

        var responses = await Task.WhenAll(
            staff.PostAsJsonAsync(StaffUri(reservationId, "replace-car"), new { carId = replacement.Id }),
            customer.PostAsJsonAsync(
                ReservationTestData.ReservationsUri,
                ReservationTestData.NewCreateBody(replacement.Id, startAt, endAt)));

        Assert.Single(responses, response => response.IsSuccessStatusCode);
        var refused = Assert.Single(responses, response => !response.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(1, await ReservationInvariants.CountActiveReservationsOfCarAsync(factory, replacement.Id));
    }

    [Fact]
    public async Task ReplaceTwoReservationsWithTheSameCarAtOnce_OnlyOneGetsTheCar()
    {
        using var staff = await SignInAsync(Roles.Staff);
        var firstCar = await ReservationTestData.InsertAvailableCarAsync(factory);
        var secondCar = await ReservationTestData.InsertAvailableCarAsync(factory, firstCar.CategoryId);
        var replacement = await ReservationTestData.InsertAvailableCarAsync(factory, firstCar.CategoryId);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var firstId = await InsertConfirmedAsync(firstCar, startAt, endAt);
        var secondId = await InsertConfirmedAsync(secondCar, startAt, endAt);

        var responses = await Task.WhenAll(
            staff.PostAsJsonAsync(StaffUri(firstId, "replace-car"), new { carId = replacement.Id }),
            staff.PostAsJsonAsync(StaffUri(secondId, "replace-car"), new { carId = replacement.Id }));

        Assert.Single(responses, response => response.IsSuccessStatusCode);
        var refused = Assert.Single(responses, response => !response.IsSuccessStatusCode);
        await ReservationTestData.AssertProblemCodeAsync(refused, HttpStatusCode.Conflict, "Reservations.Overlap");
        Assert.Equal(1, await ReservationInvariants.CountActiveReservationsOfCarAsync(factory, replacement.Id));
    }

    private Task<long> InsertConfirmedAsync(ReservationTestData.SeededCar car, DateTimeOffset startAt, DateTimeOffset endAt) =>
        ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

    private async Task<long> CreatePendingAsync(HttpClient customer)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync()).GetProperty("id").GetInt64();
    }

    private static Uri CustomerUri(long id, string action) =>
        new($"{ApiEndpoints.CustomerReservationsPrefix}/{id}/{action}", UriKind.Relative);

    private static Uri StaffUri(long id, string action) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/{action}", UriKind.Relative);

    private async Task<HttpClient> SignInAsync(string role)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await TestUsers.SignInAsync(client, factory.Services, role);

        return client;
    }

    private static void DisposeAll(IEnumerable<HttpClient> clients)
    {
        foreach (var client in clients)
        {
            client.Dispose();
        }
    }
}
