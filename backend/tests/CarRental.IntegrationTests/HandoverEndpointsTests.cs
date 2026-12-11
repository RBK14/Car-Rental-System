using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// Staff handover endpoints: issue, return, mark-late and mark-no-show.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class HandoverEndpointsTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Issue_FromConfirmed_SetsCarIssuedAndRecordsProtocol()
    {
        var reservationId = await InsertConfirmedAsync();
        using var staff = await SignInStaffAsync();

        var response = await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 12_400, energyLevel = 90, note = "ok" });

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("CarIssued", body.RootElement.GetProperty("status").GetString());
        var protocol = Assert.Single(body.RootElement.GetProperty("handoverProtocols").EnumerateArray());
        Assert.Equal("Issue", protocol.GetProperty("kind").GetString());
        Assert.Equal(12_400, protocol.GetProperty("mileage").GetInt32());
    }

    [Fact]
    public async Task Issue_WhenCarStillRented_Returns409CarStillRented()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var firstStart = new DateTimeOffset(2032, 1, 1, 10, 0, 0, TimeSpan.Zero);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            firstStart, firstStart.AddDays(2), ReservationStatus.CarIssued);
        var secondStart = firstStart.AddDays(3);
        var secondId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            secondStart, secondStart.AddDays(2), ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(IssueUri(secondId), new { mileage = 100, energyLevel = 50 });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarStillRented");
    }

    [Theory]
    [InlineData(nameof(CarStatus.Unavailable))]
    [InlineData(nameof(CarStatus.Retired))]
    public async Task Issue_WhenCarUnavailableOrRetired_Returns409CarUnavailable(string statusName)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, Enum.Parse<CarStatus>(statusName));
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 50 });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarUnavailable");
    }

    [Fact]
    public async Task Issue_FromPendingPayment_Returns409CannotIssue()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.PendingPayment);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 50 });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CannotIssue");
    }

    [Fact]
    public async Task Issue_BelowRecordedCarMileage_Returns409InvalidIssueMileage()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarMileageAsync(factory, car.Id, 29_000);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 50 });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.InvalidIssueMileage");
        await using var scope = factory.Services.CreateAsyncScope();
        var reservation = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Reservations.AsNoTracking()
            .SingleAsync(existing => existing.Id == reservationId);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public async Task Issue_AtRecordedCarMileage_Succeeds()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarMileageAsync(factory, car.Id, 29_000);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 29_000, energyLevel = 50 });

        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Return_UpdatesMileageAndCompletesWithOutstandingBalance()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt,
            ReservationStatus.Confirmed, dailyRate: 200m, penaltyAmount: 50m);

        using var staff = await SignInStaffAsync();
        (await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 80 })).EnsureSuccessStatusCode();

        var response = await staff.PostAsJsonAsync(ReturnUri(reservationId), new { mileage = 250, energyLevel = 40 });

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Completed", body.RootElement.GetProperty("status").GetString());
        Assert.True(body.RootElement.GetProperty("balance").GetDecimal() > 0);

        await using var scope = factory.Services.CreateAsyncScope();
        var updated = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Cars.AsNoTracking()
            .SingleAsync(existing => existing.Id == car.Id);
        Assert.Equal(250, updated.Mileage);
    }

    [Fact]
    public async Task Return_LowerMileage_Returns400InvalidReturnMileage()
    {
        var reservationId = await InsertConfirmedAsync();
        using var staff = await SignInStaffAsync();
        (await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 500, energyLevel = 50 })).EnsureSuccessStatusCode();

        var response = await staff.PostAsJsonAsync(ReturnUri(reservationId), new { mileage = 499, energyLevel = 50 });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.InvalidReturnMileage");
    }

    [Fact]
    public async Task Return_WithRequiresService_MarksCarUnavailableForService()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        (await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 80 })).EnsureSuccessStatusCode();

        var response = await staff.PostAsJsonAsync(
            ReturnUri(reservationId),
            new { mileage = 150, energyLevel = 40, requiresService = true, note = "Brake noise" });

        response.EnsureSuccessStatusCode();

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var updated = await dbContext.Cars.AsNoTracking().SingleAsync(existing => existing.Id == car.Id);
        Assert.Equal(CarStatus.Unavailable, updated.Status);
        Assert.Equal("Service", updated.UnavailableReason);
        var history = await dbContext.CarStatusHistory.AsNoTracking()
            .Where(entry => entry.CarId == car.Id)
            .OrderByDescending(entry => entry.ChangedAt)
            .FirstAsync();
        Assert.Equal(CarStatus.Unavailable, history.ToStatus);
        Assert.Equal("Service", history.Reason);
    }

    [Fact]
    public async Task Return_WithoutRequiresService_LeavesCarAvailable()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        (await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 80 })).EnsureSuccessStatusCode();

        var response = await staff.PostAsJsonAsync(
            ReturnUri(reservationId),
            new { mileage = 120, energyLevel = 50, requiresService = false });

        response.EnsureSuccessStatusCode();

        await using var scope = factory.Services.CreateAsyncScope();
        var updated = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Cars.AsNoTracking()
            .SingleAsync(existing => existing.Id == car.Id);
        Assert.Equal(CarStatus.Available, updated.Status);
        Assert.Null(updated.UnavailableReason);
    }

    [Fact]
    public async Task MarkLate_AfterEndAt_SetsLateReturn()
    {
        var startAt = new DateTimeOffset(2030, 6, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(startAt);
        await using var timed = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));
        using var staff = timed.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(staff, timed.Services, Roles.Staff);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);
        (await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 50 })).EnsureSuccessStatusCode();
        clock.SetUtcNow(endAt.AddMinutes(1));

        var response = await staff.PostAsync(MarkLateUri(reservationId), content: null);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("LateReturn", body.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task MarkLate_BeforeEndAt_Returns409ReturnNotYetDue()
    {
        var startAt = new DateTimeOffset(2030, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(endAt.AddMinutes(-1));
        await using var timed = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));
        using var staff = timed.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(staff, timed.Services, Roles.Staff);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);
        (await staff.PostAsJsonAsync(IssueUri(reservationId), new { mileage = 100, energyLevel = 50 })).EnsureSuccessStatusCode();

        var response = await staff.PostAsync(MarkLateUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.ReturnNotYetDue");
    }

    [Fact]
    public async Task MarkNoShow_AfterGrace_SetsNoShow()
    {
        var startAt = new DateTimeOffset(2030, 8, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(startAt.AddHours(1));
        await using var timed = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));
        using var staff = timed.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(staff, timed.Services, Roles.Staff);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        var response = await staff.PostAsync(MarkNoShowUri(reservationId), content: null);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("NoShow", body.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task MarkNoShow_BeforeGrace_Returns409NoShowTooEarly()
    {
        var startAt = new DateTimeOffset(2030, 9, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(startAt.AddMinutes(59));
        await using var timed = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));
        using var staff = timed.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(staff, timed.Services, Roles.Staff);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        var response = await staff.PostAsync(MarkNoShowUri(reservationId), content: null);

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.NoShowTooEarly");
    }

    [Fact]
    public async Task Issue_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.PostAsJsonAsync(IssueUri(1), new { mileage = 1, energyLevel = 50 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<long> InsertConfirmedAsync()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        return await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);
    }

    private static Uri IssueUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/issue", UriKind.Relative);

    private static Uri ReturnUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/return", UriKind.Relative);

    private static Uri MarkLateUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/mark-late", UriKind.Relative);

    private static Uri MarkNoShowUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/mark-no-show", UriKind.Relative);

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);
        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
