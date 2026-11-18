using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// Staff car replacement and conflict endpoints (RB-17, RB-27, RB-28).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ReservationReplacementEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri ConflictsUri = new($"{ApiEndpoints.StaffPrefix}/conflicts", UriKind.Relative);

    [Fact]
    public async Task Conflicts_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(ConflictsUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Conflicts_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(ConflictsUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Conflicts_ListsPendingAndConfirmedBlockedByLateReturn()
    {
        var startAt = new DateTimeOffset(2033, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var nextStart = endAt;
        var clock = new FakeTimeProvider(endAt.AddHours(1));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var lateId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            startAt, endAt, ReservationStatus.LateReturn);
        var confirmedId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            nextStart, nextStart.AddDays(2), ReservationStatus.Confirmed);

        var response = await staff.GetAsync(ConflictsUri);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var match = Assert.Single(body.RootElement.EnumerateArray(), item => item.GetProperty("id").GetInt64() == confirmedId);
        Assert.Equal(lateId, match.GetProperty("blockingRental").GetProperty("id").GetInt64());
        Assert.Equal("LateReturn", match.GetProperty("blockingRental").GetProperty("status").GetString());
        Assert.Equal(car.Id, match.GetProperty("car").GetProperty("id").GetInt64());
    }

    [Theory]
    [InlineData(nameof(CarStatus.Unavailable), "CarUnavailable")]
    [InlineData(nameof(CarStatus.Retired), "CarRetired")]
    public async Task Conflicts_ListsReservationsOfCarsOutOfService(string carStatus, string expectedKind)
    {
        var startAt = new DateTimeOffset(2034, 3, 1, 10, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(startAt.AddDays(-1));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            startAt, startAt.AddDays(2), ReservationStatus.Confirmed);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, Enum.Parse<CarStatus>(carStatus));

        var response = await staff.GetAsync(ConflictsUri);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var match = Assert.Single(body.RootElement.EnumerateArray(), item => item.GetProperty("id").GetInt64() == reservationId);
        Assert.Equal(expectedKind, match.GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.Null, match.GetProperty("blockingRental").ValueKind);
    }

    [Fact]
    public async Task Conflicts_CarBothBlockedAndUnavailable_IsReportedOnceAsBlockingRental()
    {
        var startAt = new DateTimeOffset(2035, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(endAt.AddHours(1));
        await using var timed = WithClock(clock);
        using var staff = await SignInStaffAsync(timed);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            startAt, endAt, ReservationStatus.LateReturn);
        var confirmedId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            endAt, endAt.AddDays(2), ReservationStatus.Confirmed);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, CarStatus.Unavailable);

        var response = await staff.GetAsync(ConflictsUri);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var match = Assert.Single(body.RootElement.EnumerateArray(), item => item.GetProperty("id").GetInt64() == confirmedId);
        Assert.Equal("BlockingRental", match.GetProperty("kind").GetString());
    }

    [Fact]
    public async Task ReplacementCars_ReturnsFreeCarsOfSameCategoryAndTransmission()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 150m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var free = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await ReservationTestData.InsertAvailableCarAsync(factory, categoryId, Transmission.Automatic);
        await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(ReplacementCarsUri(reservationId));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var ids = body.RootElement.EnumerateArray().Select(item => item.GetProperty("id").GetInt64()).ToArray();
        Assert.Contains(free.Id, ids);
        Assert.DoesNotContain(car.Id, ids);
        Assert.All(
            body.RootElement.EnumerateArray(),
            item =>
            {
                Assert.Equal(categoryId, item.GetProperty("categoryId").GetInt64());
                Assert.Equal("Manual", item.GetProperty("transmission").GetString());
            });
    }

    [Fact]
    public async Task ReplacementCars_ExcludesCarsWithOverlappingOrBlockingRentals()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 150m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var overlapping = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var blocked = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var free = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var startAt = new DateTimeOffset(2033, 2, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);
        await ReservationTestData.InsertReservationAsync(
            factory, overlapping.Id, overlapping.CategoryId, overlapping.Transmission.ToString(),
            startAt.AddDays(1), endAt.AddDays(1), ReservationStatus.PendingPayment);
        await ReservationTestData.InsertReservationAsync(
            factory, blocked.Id, blocked.CategoryId, blocked.Transmission.ToString(),
            startAt.AddDays(-5), startAt.AddDays(-3), ReservationStatus.LateReturn);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(ReplacementCarsUri(reservationId));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var ids = body.RootElement.EnumerateArray().Select(item => item.GetProperty("id").GetInt64()).ToArray();
        Assert.Contains(free.Id, ids);
        Assert.DoesNotContain(overlapping.Id, ids);
        Assert.DoesNotContain(blocked.Id, ids);
    }

    [Fact]
    public async Task ReplacementCars_WhenIssued_Returns409CannotReplaceCar()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.CarIssued);

        using var staff = await SignInStaffAsync();
        var response = await staff.GetAsync(ReplacementCarsUri(reservationId));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CannotReplaceCar");
    }

    [Fact]
    public async Task ReplacementCars_UnknownId_Returns404()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(ReplacementCarsUri(long.MaxValue));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    [Fact]
    public async Task ReplaceCar_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync(ReplaceCarUri(1), new { carId = 2 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ReplaceCar_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.PostAsJsonAsync(ReplaceCarUri(1), new { carId = 2 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReplaceCar_FromConfirmed_ChangesCarAndRecordsHistory()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var replacement = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt,
            ReservationStatus.Confirmed, dailyRate: 129m);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = replacement.Id });

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(replacement.Id, body.RootElement.GetProperty("car").GetProperty("id").GetInt64());
        Assert.Equal(258m, body.RootElement.GetProperty("totalPrice").GetDecimal());
        var history = Assert.Single(body.RootElement.GetProperty("history").EnumerateArray()
, entry => entry.GetProperty("event").GetString() == "CarReplaced");
        Assert.Equal(car.Id, history.GetProperty("oldCarId").GetInt64());
        Assert.Equal(replacement.Id, history.GetProperty("newCarId").GetInt64());
    }

    [Fact]
    public async Task ReplaceCar_WhenDifferentCategory_Returns409InvalidReplacementCar()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var other = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = other.Id });

        await ReservationTestData.AssertProblemCodeAsync(
            response, HttpStatusCode.Conflict, "Reservations.InvalidReplacementCar");
    }

    [Fact]
    public async Task ReplaceCar_WhenDifferentTransmission_Returns409InvalidReplacementCar()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var other = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId, Transmission.Automatic);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = other.Id });

        await ReservationTestData.AssertProblemCodeAsync(
            response, HttpStatusCode.Conflict, "Reservations.InvalidReplacementCar");
    }

    [Fact]
    public async Task ReplaceCar_WhenIssued_Returns409CannotReplaceCar()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var replacement = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.CarIssued);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = replacement.Id });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CannotReplaceCar");
    }

    [Fact]
    public async Task ReplaceCar_WhenReplacementUnavailable_Returns409CarUnavailable()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var replacement = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await ReservationTestData.SetCarStatusAsync(factory, replacement.Id, CarStatus.Unavailable);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = replacement.Id });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarUnavailable");
    }

    [Fact]
    public async Task ReplaceCar_WhenReplacementStillRented_Returns409CarStillRented()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var replacement = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var startAt = new DateTimeOffset(2033, 3, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);
        await ReservationTestData.InsertReservationAsync(
            factory, replacement.Id, replacement.CategoryId, replacement.Transmission.ToString(),
            startAt.AddDays(-5), startAt.AddDays(-3), ReservationStatus.LateReturn);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = replacement.Id });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarStillRented");
    }

    [Fact]
    public async Task ReplaceCar_WhenPeriodOverlaps_Returns409Overlap()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var replacement = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var startAt = new DateTimeOffset(2033, 4, 1, 10, 0, 0, TimeSpan.Zero);
        var endAt = startAt.AddDays(2);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);
        await ReservationTestData.InsertReservationAsync(
            factory, replacement.Id, replacement.CategoryId, replacement.Transmission.ToString(),
            startAt.AddDays(1), endAt.AddDays(1), ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = replacement.Id });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.Overlap");
    }

    [Fact]
    public async Task ReplaceCar_UnknownCar_Returns404CarNotFound()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        using var staff = await SignInStaffAsync();
        var response = await staff.PostAsJsonAsync(ReplaceCarUri(reservationId), new { carId = long.MaxValue });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.CarNotFound");
    }

    [Fact]
    public async Task ReplaceCar_UnknownReservation_Returns404()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.PostAsJsonAsync(ReplaceCarUri(long.MaxValue), new { carId = 1 });

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    private static Uri ReplacementCarsUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/replacement-cars", UriKind.Relative);

    private static Uri ReplaceCarUri(long id) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{id}/replace-car", UriKind.Relative);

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
