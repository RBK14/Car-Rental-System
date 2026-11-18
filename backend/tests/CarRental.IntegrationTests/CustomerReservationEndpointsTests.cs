using System.Net;
using System.Net.Http.Json;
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
/// Customer reservation reads and cancel: <c>GET /mine</c>, <c>GET /{id}</c>, <c>POST /{id}/cancel</c>.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CustomerReservationEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri MineUri = new($"{ApiEndpoints.CustomerReservationsPrefix}/mine", UriKind.Relative);

    [Fact]
    public async Task ListMine_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(MineUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.Admin)]
    public async Task ListMine_ForNonCustomer_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.GetAsync(MineUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ListMine_ReturnsOnlyOwnReservations()
    {
        using var customer = await SignInCustomerAsync();
        using var other = await SignInCustomerAsync();
        var ownId = await CreatePendingAsync(customer);
        var otherId = await CreatePendingAsync(other);

        var response = await customer.GetAsync(MineUri);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var ids = body.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("id").GetInt64())
            .ToArray();
        Assert.Contains(ownId, ids);
        Assert.DoesNotContain(otherId, ids);

        var customerId = await ReservationTestData.CurrentUserIdAsync(customer);
        await using var scope = factory.Services.CreateAsyncScope();
        var owners = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Reservations.AsNoTracking()
            .Where(reservation => ids.Contains(reservation.Id))
            .Select(reservation => reservation.CustomerId)
            .Distinct()
            .ToListAsync();
        Assert.Equal([customerId], owners);
    }

    [Fact]
    public async Task ListMine_FiltersByStatus()
    {
        using var customer = await SignInCustomerAsync();
        var pendingId = await CreatePendingAsync(customer);
        var confirmedId = await CreatePendingAsync(customer);
        (await customer.PostAsync(PayUri(confirmedId), content: null)).EnsureSuccessStatusCode();

        var response = await customer.GetAsync(new Uri($"{MineUri}?status=Confirmed", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var ids = body.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("id").GetInt64())
            .ToArray();
        Assert.Contains(confirmedId, ids);
        Assert.DoesNotContain(pendingId, ids);
        Assert.All(
            body.RootElement.GetProperty("items").EnumerateArray(),
            item => Assert.Equal("Confirmed", item.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task ListMine_SortsByNumberDescending()
    {
        using var customer = await SignInCustomerAsync();
        await CreatePendingAsync(customer);
        await CreatePendingAsync(customer);

        var response = await customer.GetAsync(new Uri($"{MineUri}?sort=-number", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var numbers = body.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("number").GetString()!)
            .ToArray();
        Assert.True(numbers.Length >= 2);
        Assert.Equal(numbers.OrderByDescending(number => number, StringComparer.Ordinal).ToArray(), numbers);
    }

    [Fact]
    public async Task ListMine_InvalidSort_Returns400()
    {
        using var customer = await SignInCustomerAsync();

        var response = await customer.GetAsync(new Uri($"{MineUri}?sort=unknown", UriKind.Relative));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Paging.InvalidSort"], codes["sort"]);
    }

    [Fact]
    public async Task ListMine_InvalidStatus_Returns400()
    {
        using var customer = await SignInCustomerAsync();

        var response = await customer.GetAsync(new Uri($"{MineUri}?status=999", UriKind.Relative));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Reservations.InvalidStatus"], codes["status"]);
    }

    [Fact]
    public async Task Get_OwnReservation_ReturnsDetailsWithBalance()
    {
        using var customer = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(customer);

        var response = await customer.GetAsync(DetailsUri(reservationId));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(reservationId, body.RootElement.GetProperty("id").GetInt64());
        Assert.Equal("PendingPayment", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(
            body.RootElement.GetProperty("totalPrice").GetDecimal(),
            body.RootElement.GetProperty("balance").GetDecimal());
        Assert.Equal(0m, body.RootElement.GetProperty("penaltyAmount").GetDecimal());
    }

    [Fact]
    public async Task Get_SomeoneElsesReservation_Returns404()
    {
        using var owner = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(owner);
        using var other = await SignInCustomerAsync();

        var response = await other.GetAsync(DetailsUri(reservationId));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    [Fact]
    public async Task Cancel_PendingPayment_SetsCancelledAndFreesPeriod()
    {
        using var customer = await SignInCustomerAsync();
        var customerId = await ReservationTestData.CurrentUserIdAsync(customer);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var created = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));
        created.EnsureSuccessStatusCode();
        using var createdBody = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var reservationId = createdBody.RootElement.GetProperty("id").GetInt64();

        var response = await customer.PostAsync(CancelUri(reservationId), content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Cancelled", body.RootElement.GetProperty("status").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var history = await dbContext.Set<ReservationHistory>().AsNoTracking()
            .SingleAsync(entry => entry.ReservationId == reservationId && entry.Event == ReservationEvent.Cancelled);
        Assert.Equal(ReservationStatus.PendingPayment, history.FromStatus);
        Assert.Equal(customerId, history.ChangedBy);

        using var other = await SignInCustomerAsync();
        var rebook = await other.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));
        Assert.Equal(HttpStatusCode.Created, rebook.StatusCode);
    }

    [Fact]
    public async Task Cancel_Confirmed_SetsCancelled()
    {
        using var customer = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(customer);
        (await customer.PostAsync(PayUri(reservationId), content: null)).EnsureSuccessStatusCode();

        var response = await customer.PostAsync(CancelUri(reservationId), content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Cancelled", body.RootElement.GetProperty("status").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var history = await scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .Set<ReservationHistory>().AsNoTracking()
            .SingleAsync(entry => entry.ReservationId == reservationId && entry.Event == ReservationEvent.Cancelled);
        Assert.Equal(ReservationStatus.Confirmed, history.FromStatus);
    }

    [Fact]
    public async Task Cancel_CarIssued_Returns409CannotCancel()
    {
        using var customer = await SignInCustomerAsync();
        var customerId = await ReservationTestData.CurrentUserIdAsync(customer);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory,
            car.Id,
            car.CategoryId,
            car.Transmission.ToString(),
            startAt,
            endAt,
            ReservationStatus.CarIssued,
            customerId);

        var response = await customer.PostAsync(CancelUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CannotCancel");
    }

    [Fact]
    public async Task Cancel_AlreadyCancelled_Returns409CannotCancel()
    {
        using var customer = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(customer);
        (await customer.PostAsync(CancelUri(reservationId), content: null)).EnsureSuccessStatusCode();

        var response = await customer.PostAsync(CancelUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CannotCancel");
    }

    [Fact]
    public async Task Cancel_SomeoneElsesReservation_Returns404()
    {
        using var owner = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(owner);
        using var other = await SignInCustomerAsync();

        var response = await other.PostAsync(CancelUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    [Fact]
    public async Task Cancel_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.PostAsync(CancelUri(1), content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<long> CreatePendingAsync(HttpClient customer)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return body.RootElement.GetProperty("id").GetInt64();
    }

    private static Uri DetailsUri(long id) =>
        new($"{ApiEndpoints.CustomerReservationsPrefix}/{id}", UriKind.Relative);

    private static Uri PayUri(long id) =>
        new($"{ApiEndpoints.CustomerReservationsPrefix}/{id}/pay", UriKind.Relative);

    private static Uri CancelUri(long id) =>
        new($"{ApiEndpoints.CustomerReservationsPrefix}/{id}/cancel", UriKind.Relative);

    private async Task<HttpClient> SignInCustomerAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
