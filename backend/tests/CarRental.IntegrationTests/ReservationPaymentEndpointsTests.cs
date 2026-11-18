using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Payments;
using CarRental.Api.SharedKernel;
using CarRental.IntegrationTests.Infrastructure;

using ErrorOr;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>POST /api/reservations/{id}/pay</c>: settle balance, confirm pending payment, idempotent under concurrency.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ReservationPaymentEndpointsTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Pay_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.PostAsync(PayUri(1), content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.Admin)]
    public async Task Pay_ForNonCustomer_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.PostAsync(PayUri(1), content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Pay_PendingPayment_ConfirmsAndClearsBalance()
    {
        using var customer = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(customer);

        var response = await customer.PostAsync(PayUri(reservationId), content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var totalPrice = body.RootElement.GetProperty("totalPrice").GetDecimal();
        Assert.Equal("Confirmed", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(0m, body.RootElement.GetProperty("balance").GetDecimal());

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var payments = await dbContext.Set<Payment>().AsNoTracking()
            .Where(payment => payment.ReservationId == reservationId)
            .ToListAsync();
        Assert.Single(payments);
        Assert.Equal(totalPrice, payments[0].Amount);

        var paid = await dbContext.Set<ReservationHistory>().AsNoTracking()
            .SingleAsync(entry => entry.ReservationId == reservationId && entry.Event == ReservationEvent.Paid);
        Assert.Equal(ReservationStatus.PendingPayment, paid.FromStatus);
        Assert.Equal(ReservationStatus.Confirmed, paid.ToStatus);
    }

    [Fact]
    public async Task Pay_WhenBalanceIsZero_Returns200WithoutNewPayment()
    {
        using var customer = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(customer);
        (await customer.PostAsync(PayUri(reservationId), content: null)).EnsureSuccessStatusCode();

        var response = await customer.PostAsync(PayUri(reservationId), content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Confirmed", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(0m, body.RootElement.GetProperty("balance").GetDecimal());

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(
            1,
            await dbContext.Set<Payment>().CountAsync(payment => payment.ReservationId == reservationId));
        Assert.Equal(
            1,
            await dbContext.Set<ReservationHistory>()
                .CountAsync(entry => entry.ReservationId == reservationId && entry.Event == ReservationEvent.Paid));
    }

    [Fact]
    public async Task Pay_TwoParallelRequests_OnePaymentAndOnePaidHistory()
    {
        using var customer = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(customer);

        var responses = await Task.WhenAll(
            customer.PostAsync(PayUri(reservationId), content: null),
            customer.PostAsync(PayUri(reservationId), content: null));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(
            1,
            await dbContext.Set<Payment>().CountAsync(payment => payment.ReservationId == reservationId));
        Assert.Equal(
            1,
            await dbContext.Set<ReservationHistory>()
                .CountAsync(entry => entry.ReservationId == reservationId && entry.Event == ReservationEvent.Paid));
    }

    [Fact]
    public async Task Pay_SomeoneElsesReservation_Returns404()
    {
        using var owner = await SignInCustomerAsync();
        var reservationId = await CreatePendingAsync(owner);
        using var other = await SignInCustomerAsync();

        var response = await other.PostAsync(PayUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    [Fact]
    public async Task Pay_CancelledReservation_Returns409CannotPay()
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
            ReservationStatus.Cancelled,
            customerId);

        var response = await customer.PostAsync(PayUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CannotPay");
    }

    [Fact]
    public async Task Pay_WhenGatewayDeclines_Returns409PaymentDeclined()
    {
        await using var declined = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPaymentGateway>();
                services.AddSingleton<IPaymentGateway, DecliningPaymentGateway>();
            }));
        using var client = declined.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(client, declined.Services, Roles.Customer);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var created = await client.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));
        created.EnsureSuccessStatusCode();
        using var createdBody = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var reservationId = createdBody.RootElement.GetProperty("id").GetInt64();

        var response = await client.PostAsync(PayUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.PaymentDeclined");

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await dbContext.Set<Payment>().AsNoTracking()
            .Where(payment => payment.ReservationId == reservationId)
            .ToListAsync());
        Assert.Equal(
            ReservationStatus.PendingPayment,
            await dbContext.Reservations.AsNoTracking()
                .Where(reservation => reservation.Id == reservationId)
                .Select(reservation => reservation.Status)
                .SingleAsync());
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

    private static Uri PayUri(long id) =>
        new($"{ApiEndpoints.CustomerReservationsPrefix}/{id}/pay", UriKind.Relative);

    private async Task<HttpClient> SignInCustomerAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private sealed class DecliningPaymentGateway : IPaymentGateway
    {
        public Task<ErrorOr<Success>> ChargeAsync(
            long reservationId,
            decimal amount,
            CancellationToken cancellationToken) =>
            Task.FromResult<ErrorOr<Success>>(Errors.Reservations.PaymentDeclined);
    }
}
