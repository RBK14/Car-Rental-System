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
/// Staff reservation management: list, details, notes and cancel.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class StaffReservationEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri StaffReservationsUri = new($"{ApiEndpoints.StaffPrefix}/reservations", UriKind.Relative);

    [Fact]
    public async Task List_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(StaffReservationsUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(StaffReservationsUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task List_SearchesByCustomerLastNameAndNumber()
    {
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, firstName: "Anna", lastName: $"Zielinska{token}");
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt,
            ReservationStatus.Confirmed, customer.Id);

        using var staff = await SignInStaffAsync();

        var byName = await staff.GetAsync(new Uri($"{StaffReservationsUri}?search=Zielinska{token}", UriKind.Relative));
        byName.EnsureSuccessStatusCode();
        using var nameBody = JsonDocument.Parse(await byName.Content.ReadAsStringAsync());
        Assert.Contains(
            nameBody.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == reservationId);

        await using var scope = factory.Services.CreateAsyncScope();
        var number = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Reservations.AsNoTracking()
            .Where(reservation => reservation.Id == reservationId)
            .Select(reservation => reservation.Number)
            .SingleAsync();

        var byNumber = await staff.GetAsync(new Uri($"{StaffReservationsUri}?search={number}", UriKind.Relative));
        byNumber.EnsureSuccessStatusCode();
        using var numberBody = JsonDocument.Parse(await byNumber.Content.ReadAsStringAsync());
        Assert.Contains(
            numberBody.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == reservationId
                && item.GetProperty("customer").GetProperty("lastName").GetString() == $"Zielinska{token}");
    }

    [Fact]
    public async Task List_FiltersByStatusAndOverlappingTerm()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var startAt = new DateTimeOffset(2031, 5, 10, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var matchingId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);
        await ReservationTestData.InsertReservationAsync(
            factory,
            car.Id,
            car.CategoryId,
            car.Transmission.ToString(),
            startAt.AddDays(10),
            endAt.AddDays(10),
            ReservationStatus.PendingPayment);

        using var staff = await SignInStaffAsync();
        var from = startAt.AddDays(-1).ToString("O");
        var to = startAt.AddDays(1).ToString("O");
        var response = await staff.GetAsync(
            new Uri($"{StaffReservationsUri}?status=Confirmed&from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var ids = body.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("id").GetInt64())
            .ToArray();
        Assert.Contains(matchingId, ids);
        Assert.All(
            body.RootElement.GetProperty("items").EnumerateArray(),
            item => Assert.Equal("Confirmed", item.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Get_ReturnsDetailsWithCustomerCarPaymentsHistory()
    {
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services, Roles.Customer, firstName: "Piotr", lastName: $"Wisniewski{token}",
            phoneNumber: TestAccounts.NewPhoneDigits());
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt,
            ReservationStatus.Confirmed, customer.Id, dailyRate: 129m);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(DetailsUri(reservationId));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(reservationId, body.RootElement.GetProperty("id").GetInt64());
        Assert.Equal("Piotr", body.RootElement.GetProperty("customer").GetProperty("firstName").GetString());
        Assert.Equal(customer.PhoneNumber, body.RootElement.GetProperty("customer").GetProperty("phoneNumber").GetString());
        Assert.Equal(car.Id, body.RootElement.GetProperty("car").GetProperty("id").GetInt64());
        Assert.Equal(0, body.RootElement.GetProperty("car").GetProperty("mileage").GetInt32());
        Assert.True(body.RootElement.GetProperty("payments").GetArrayLength() >= 0);
        Assert.True(body.RootElement.GetProperty("history").GetArrayLength() >= 0);
        Assert.Equal(258m, body.RootElement.GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Get_IncludesCurrentCarMileage()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var entity = await dbContext.Cars.SingleAsync(existing => existing.Id == car.Id);
            entity.RecordMileage(42_000);
            await dbContext.SaveChangesAsync();
        }

        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(DetailsUri(reservationId));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(42_000, body.RootElement.GetProperty("car").GetProperty("mileage").GetInt32());
    }

    [Fact]
    public async Task Get_UnknownId_Returns404()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(DetailsUri(long.MaxValue));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    [Fact]
    public async Task UpdateNotes_ReplacesNotes()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PatchAsJsonAsync(NotesUri(reservationId), new { notes = "  Call back  " });

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Call back", body.RootElement.GetProperty("notes").GetString());
    }

    [Fact]
    public async Task Cancel_FromConfirmed_SetsCancelled()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsync(CancelUri(reservationId), content: null);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Cancelled", body.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Cancel_AfterIssue_Returns409CannotCancel()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.CarIssued);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsync(CancelUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CannotCancel");
    }

    private static Uri DetailsUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}", UriKind.Relative);

    private static Uri NotesUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/notes", UriKind.Relative);

    private static Uri CancelUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/cancel", UriKind.Relative);

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);
        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
