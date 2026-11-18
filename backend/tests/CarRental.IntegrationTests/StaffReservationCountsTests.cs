using System.Net;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Staff reservation counts endpoint for tabs and the sidebar.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class StaffReservationCountsTests(CarRentalApiFactory factory)
{
    private static readonly Uri CountsUri = new($"{ApiEndpoints.StaffPrefix}/reservations/counts", UriKind.Relative);

    [Fact]
    public async Task Counts_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(CountsUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Counts_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(CountsUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Counts_WithSearch_MatchesListFilters()
    {
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, firstName: "Ewa", lastName: $"Nowak{token}");
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var confirmedId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt,
            ReservationStatus.Confirmed, customer.Id);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            startAt.AddDays(5), endAt.AddDays(5), ReservationStatus.PendingPayment, customer.Id);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(
            new Uri($"{CountsUri}?search=Nowak{token}", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, body.RootElement.GetProperty("all").GetInt32());
        Assert.Equal(1, body.RootElement.GetProperty("confirmed").GetInt32());
        Assert.Equal(1, body.RootElement.GetProperty("pendingPayment").GetInt32());
        Assert.Equal(1, body.RootElement.GetProperty("toIssue").GetInt32());
        Assert.Equal(0, body.RootElement.GetProperty("toReturn").GetInt32());

        await using var scope = factory.Services.CreateAsyncScope();
        Assert.Equal(
            confirmedId,
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Reservations.AsNoTracking()
                .Where(reservation => reservation.Id == confirmedId)
                .Select(reservation => reservation.Id)
                .SingleAsync());
    }

    [Fact]
    public async Task Counts_ToIssueAndToReturn_AggregateStatuses()
    {
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, lastName: $"Counts{token}");
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var startAt = new DateTimeOffset(2042, 3, 1, 10, 0, 0, TimeSpan.Zero);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            startAt, startAt.AddDays(1), ReservationStatus.Confirmed, customer.Id);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            startAt.AddDays(3), startAt.AddDays(4), ReservationStatus.CarIssued, customer.Id);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            startAt.AddDays(6), startAt.AddDays(7), ReservationStatus.LateReturn, customer.Id);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(
            new Uri($"{CountsUri}?search=Counts{token}", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(1, body.RootElement.GetProperty("toIssue").GetInt32());
        Assert.Equal(2, body.RootElement.GetProperty("toReturn").GetInt32());
        Assert.Equal(3, body.RootElement.GetProperty("all").GetInt32());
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
