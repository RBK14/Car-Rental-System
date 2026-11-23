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
/// <c>POST /api/reservations</c>: customer booking with frozen rate, history and overlap handling.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ReservationEndpointsTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Create_WithoutSession_Returns401()
    {
        using var client = CreateClient();
        var (startAt, endAt) = ReservationTestData.NewTerm();

        var response = await client.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(1, startAt, endAt));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.Admin)]
    public async Task Create_ForNonCustomer_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();

        var response = await client.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_Returns201WithNumberFrozenRateAndCreatedHistory()
    {
        using var customer = await SignInCustomerAsync();
        var customerId = await ReservationTestData.CurrentUserIdAsync(customer);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();

        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("id").GetInt64();
        Assert.Equal($"{ApiEndpoints.CustomerReservationsPrefix}/{id}", response.Headers.Location?.OriginalString);
        Assert.Matches(@"^R-\d{4}-\d{6}$", body.RootElement.GetProperty("number").GetString()!);
        Assert.Equal("PendingPayment", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(car.Id, body.RootElement.GetProperty("carId").GetInt64());
        Assert.Equal(car.CategoryId, body.RootElement.GetProperty("categoryId").GetInt64());
        Assert.Equal(car.Transmission.ToString(), body.RootElement.GetProperty("transmission").GetString());
        Assert.Equal(car.DailyRate, body.RootElement.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(2, body.RootElement.GetProperty("days").GetInt32());
        Assert.Equal(car.DailyRate * 2, body.RootElement.GetProperty("totalPrice").GetDecimal());
        Assert.Equal(0m, body.RootElement.GetProperty("penaltyAmount").GetDecimal());
        Assert.Equal(car.DailyRate * 2, body.RootElement.GetProperty("balance").GetDecimal());

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var history = await dbContext.Set<ReservationHistory>()
            .AsNoTracking()
            .SingleAsync(entry => entry.ReservationId == id);
        Assert.Equal(ReservationEvent.Created, history.Event);
        Assert.Equal(ReservationStatus.PendingPayment, history.ToStatus);
        Assert.Equal(customerId, history.ChangedBy);
    }

    [Fact]
    public async Task Create_AfterCategoryRateChange_KeepsFrozenRate()
    {
        using var customer = await SignInCustomerAsync();
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        (await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt))).EnsureSuccessStatusCode();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var category = await dbContext.Categories.SingleAsync(existing => existing.Id == categoryId);
            category.ChangeDailyRate(179m);
            await dbContext.SaveChangesAsync();
        }

        using var other = await SignInCustomerAsync();
        var secondCar = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var later = ReservationTestData.NewTerm();
        var response = await other.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(secondCar.Id, later.StartAt, later.EndAt));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(179m, body.RootElement.GetProperty("dailyRate").GetDecimal());

        await using var read = factory.Services.CreateAsyncScope();
        var first = await read.ServiceProvider.GetRequiredService<AppDbContext>().Reservations
            .AsNoTracking()
            .Where(reservation => reservation.CarId == car.Id)
            .OrderByDescending(reservation => reservation.Id)
            .FirstAsync();
        Assert.Equal(129m, first.DailyRate);
    }

    [Fact]
    public async Task Create_InvalidBody_Returns400WithCodesPerField()
    {
        using var customer = await SignInCustomerAsync();

        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            new { carId = (long?)null, startAt = (DateTimeOffset?)null, endAt = (DateTimeOffset?)null, acceptTerms = false });

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Reservations.CarIdRequired"], codes["carId"]);
        Assert.Equal(["Reservations.StartAtRequired"], codes["startAt"]);
        Assert.Equal(["Reservations.EndAtRequired"], codes["endAt"]);
        Assert.Equal(["Reservations.TermsNotAccepted"], codes["acceptTerms"]);
    }

    [Fact]
    public async Task Create_EndNotAfterStart_Returns400InvalidEndAt()
    {
        using var customer = await SignInCustomerAsync();
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, _) = ReservationTestData.NewTerm();

        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, startAt));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Reservations.InvalidEndAt"], codes["endAt"]);
    }

    [Fact]
    public async Task Create_StartInPast_Returns400StartInPast()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2030, 6, 2, 12, 0, 0, TimeSpan.Zero));
        await using var timed = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));
        using var client = timed.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        await TestUsers.SignInAsync(client, timed.Services, Roles.Customer);
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var pastStart = clock.GetUtcNow().AddDays(-1);
        var pastEnd = pastStart.AddDays(2);

        var response = await client.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, pastStart, pastEnd));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Reservations.StartInPast"], codes["startAt"]);
    }

    [Fact]
    public async Task Create_UnknownCar_Returns404CarNotFound()
    {
        using var customer = await SignInCustomerAsync();
        var (startAt, endAt) = ReservationTestData.NewTerm();

        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(long.MaxValue, startAt, endAt));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.CarNotFound");
    }

    [Theory]
    [InlineData(nameof(CarStatus.Unavailable))]
    [InlineData(nameof(CarStatus.Retired))]
    public async Task Create_CarNotAvailable_Returns409CarUnavailable(string statusName)
    {
        using var customer = await SignInCustomerAsync();
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, Enum.Parse<CarStatus>(statusName));
        var (startAt, endAt) = ReservationTestData.NewTerm();

        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarUnavailable");
    }

    [Fact]
    public async Task Create_CarWithOverdueIssuedRental_Returns409CarStillRented()
    {
        using var customer = await SignInCustomerAsync();
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var overdueStart = new DateTimeOffset(2020, 1, 1, 10, 0, 0, TimeSpan.Zero);
        await ReservationTestData.InsertReservationAsync(
            factory,
            car.Id,
            car.CategoryId,
            car.Transmission.ToString(),
            overdueStart,
            overdueStart.AddDays(2),
            ReservationStatus.CarIssued);

        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarStillRented");
    }

    [Fact]
    public async Task Create_CarWithLateReturn_Returns409CarStillRented()
    {
        using var customer = await SignInCustomerAsync();
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        await ReservationTestData.InsertReservationAsync(
            factory,
            car.Id,
            car.CategoryId,
            car.Transmission.ToString(),
            startAt.AddDays(-10),
            startAt.AddDays(-3),
            ReservationStatus.LateReturn);

        var response = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarStillRented");
    }

    [Fact]
    public async Task Create_OverlappingTerm_Returns409Overlap()
    {
        using var first = await SignInCustomerAsync();
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        (await first.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt))).EnsureSuccessStatusCode();

        using var second = await SignInCustomerAsync();
        var response = await second.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt.AddDays(1), endAt.AddDays(1)));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.Overlap");
    }

    [Fact]
    public async Task Create_BackToBackTerms_Succeeds()
    {
        using var first = await SignInCustomerAsync();
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        (await first.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt))).EnsureSuccessStatusCode();

        using var second = await SignInCustomerAsync();
        var response = await second.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, endAt, endAt.AddDays(2)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Create_TwoParallelRequests_OneSucceedsAndOneOverlaps()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        using var first = await SignInCustomerAsync();
        using var second = await SignInCustomerAsync();
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var body = ReservationTestData.NewCreateBody(car.Id, startAt, endAt);

        var tasks = new[]
        {
            first.PostAsJsonAsync(ReservationTestData.ReservationsUri, body),
            second.PostAsJsonAsync(ReservationTestData.ReservationsUri, body),
        };
        var responses = await Task.WhenAll(tasks);

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        await ReservationTestData.AssertProblemCodeAsync(conflict, HttpStatusCode.Conflict, "Reservations.Overlap");
    }

    private async Task<HttpClient> SignInCustomerAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
