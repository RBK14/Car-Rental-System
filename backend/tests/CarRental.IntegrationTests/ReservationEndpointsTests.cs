using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>POST /api/reservations</c>: customer booking with frozen rate, history and overlap handling.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ReservationEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri ReservationsUri = new(ApiEndpoints.ReservationsPrefix, UriKind.Relative);

    /// <summary>Unique future term per call, so tests sharing the seeded database do not overlap.</summary>
    private static (DateTimeOffset StartAt, DateTimeOffset EndAt) NewTerm()
    {
        var startAt = new DateTimeOffset(2030, 1, 1, 10, 0, 0, TimeSpan.Zero)
            .AddDays(Random.Shared.Next(0, 10_000))
            .AddMinutes(Random.Shared.Next(0, 60 * 24));

        return (startAt, startAt.AddDays(2));
    }

    [Fact]
    public async Task Create_WithoutSession_Returns401()
    {
        using var client = CreateClient();
        var (startAt, endAt) = NewTerm();

        var response = await client.PostAsJsonAsync(ReservationsUri, NewBody(1, startAt, endAt));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.Admin)]
    public async Task Create_ForNonCustomer_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);
        var car = await InsertAvailableCarAsync();
        var (startAt, endAt) = NewTerm();

        var response = await client.PostAsJsonAsync(ReservationsUri, NewBody(car.Id, startAt, endAt));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_Returns201WithNumberFrozenRateAndCreatedHistory()
    {
        using var customer = await SignInCustomerAsync();
        var customerId = await CurrentUserIdAsync(customer);
        var car = await InsertAvailableCarAsync();
        var (startAt, endAt) = NewTerm();

        var response = await customer.PostAsJsonAsync(ReservationsUri, NewBody(car.Id, startAt, endAt));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("id").GetInt64();
        Assert.Equal($"{ApiEndpoints.ReservationsPrefix}/{id}", response.Headers.Location?.OriginalString);
        Assert.Matches(@"^R-\d{4}-\d{6}$", body.RootElement.GetProperty("number").GetString()!);
        Assert.Equal("PendingPayment", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(car.Id, body.RootElement.GetProperty("carId").GetInt64());
        Assert.Equal(car.CategoryId, body.RootElement.GetProperty("categoryId").GetInt64());
        Assert.Equal(car.Transmission.ToString(), body.RootElement.GetProperty("transmission").GetString());
        Assert.Equal(car.DailyRate, body.RootElement.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(2, body.RootElement.GetProperty("days").GetInt32());
        Assert.Equal(car.DailyRate * 2, body.RootElement.GetProperty("totalPrice").GetDecimal());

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
        var categoryId = await InsertCategoryAsync(129m);
        var car = await InsertAvailableCarAsync(categoryId);
        var (startAt, endAt) = NewTerm();
        (await customer.PostAsJsonAsync(ReservationsUri, NewBody(car.Id, startAt, endAt))).EnsureSuccessStatusCode();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var category = await dbContext.Categories.SingleAsync(existing => existing.Id == categoryId);
            category.ChangeDailyRate(179m);
            await dbContext.SaveChangesAsync();
        }

        using var other = await SignInCustomerAsync();
        var secondCar = await InsertAvailableCarAsync(categoryId);
        var later = NewTerm();
        var response = await other.PostAsJsonAsync(
            ReservationsUri,
            NewBody(secondCar.Id, later.StartAt, later.EndAt));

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
            ReservationsUri,
            new { carId = (long?)null, startAt = (DateTimeOffset?)null, endAt = (DateTimeOffset?)null, acceptTerms = false });

        var codes = await ValidationCodesAsync(response);
        Assert.Equal(["Reservations.CarIdRequired"], codes["carId"]);
        Assert.Equal(["Reservations.StartAtRequired"], codes["startAt"]);
        Assert.Equal(["Reservations.EndAtRequired"], codes["endAt"]);
        Assert.Equal(["Reservations.TermsNotAccepted"], codes["acceptTerms"]);
    }

    [Fact]
    public async Task Create_EndNotAfterStart_Returns400InvalidEndAt()
    {
        using var customer = await SignInCustomerAsync();
        var car = await InsertAvailableCarAsync();
        var (startAt, _) = NewTerm();

        var response = await customer.PostAsJsonAsync(
            ReservationsUri,
            NewBody(car.Id, startAt, startAt));

        var codes = await ValidationCodesAsync(response);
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
        var car = await InsertAvailableCarAsync();
        var pastStart = clock.GetUtcNow().AddDays(-1);
        var pastEnd = pastStart.AddDays(2);

        var response = await client.PostAsJsonAsync(
            ReservationsUri,
            NewBody(car.Id, pastStart, pastEnd));

        var codes = await ValidationCodesAsync(response);
        Assert.Equal(["Reservations.StartInPast"], codes["startAt"]);
    }

    [Fact]
    public async Task Create_UnknownCar_Returns404CarNotFound()
    {
        using var customer = await SignInCustomerAsync();
        var (startAt, endAt) = NewTerm();

        var response = await customer.PostAsJsonAsync(ReservationsUri, NewBody(long.MaxValue, startAt, endAt));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.CarNotFound");
    }

    [Theory]
    [InlineData(nameof(CarStatus.Unavailable))]
    [InlineData(nameof(CarStatus.Retired))]
    public async Task Create_CarNotAvailable_Returns409CarUnavailable(string statusName)
    {
        using var customer = await SignInCustomerAsync();
        var car = await InsertAvailableCarAsync();
        await SetCarStatusAsync(car.Id, Enum.Parse<CarStatus>(statusName));
        var (startAt, endAt) = NewTerm();

        var response = await customer.PostAsJsonAsync(ReservationsUri, NewBody(car.Id, startAt, endAt));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarUnavailable");
    }

    [Fact]
    public async Task Create_CarWithLateReturn_Returns409CarUnavailable()
    {
        using var customer = await SignInCustomerAsync();
        var car = await InsertAvailableCarAsync();
        var (startAt, endAt) = NewTerm();
        await InsertReservationAsync(
            car.Id,
            car.CategoryId,
            car.Transmission.ToString(),
            startAt.AddDays(-10),
            startAt.AddDays(-3),
            ReservationStatus.LateReturn);

        var response = await customer.PostAsJsonAsync(ReservationsUri, NewBody(car.Id, startAt, endAt));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.CarUnavailable");
    }

    [Fact]
    public async Task Create_OverlappingTerm_Returns409Overlap()
    {
        using var first = await SignInCustomerAsync();
        var car = await InsertAvailableCarAsync();
        var (startAt, endAt) = NewTerm();
        (await first.PostAsJsonAsync(ReservationsUri, NewBody(car.Id, startAt, endAt))).EnsureSuccessStatusCode();

        using var second = await SignInCustomerAsync();
        var response = await second.PostAsJsonAsync(
            ReservationsUri,
            NewBody(car.Id, startAt.AddDays(1), endAt.AddDays(1)));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Reservations.Overlap");
    }

    [Fact]
    public async Task Create_BackToBackTerms_Succeeds()
    {
        using var first = await SignInCustomerAsync();
        var car = await InsertAvailableCarAsync();
        var (startAt, endAt) = NewTerm();
        (await first.PostAsJsonAsync(ReservationsUri, NewBody(car.Id, startAt, endAt))).EnsureSuccessStatusCode();

        using var second = await SignInCustomerAsync();
        var response = await second.PostAsJsonAsync(
            ReservationsUri,
            NewBody(car.Id, endAt, endAt.AddDays(2)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Create_TwoParallelRequests_OneSucceedsAndOneOverlaps()
    {
        var car = await InsertAvailableCarAsync();
        using var first = await SignInCustomerAsync();
        using var second = await SignInCustomerAsync();
        var (startAt, endAt) = NewTerm();
        var body = NewBody(car.Id, startAt, endAt);

        var tasks = new[]
        {
            first.PostAsJsonAsync(ReservationsUri, body),
            second.PostAsJsonAsync(ReservationsUri, body),
        };
        var responses = await Task.WhenAll(tasks);

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertProblemCodeAsync(conflict, HttpStatusCode.Conflict, "Reservations.Overlap");
    }

    private static object NewBody(
        long carId,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        bool acceptTerms = true) =>
        new
        {
            carId,
            startAt,
            endAt,
            acceptTerms,
        };

    private async Task<HttpClient> SignInCustomerAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private async Task<long> InsertCategoryAsync(decimal dailyRate)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "INSERT INTO catalog.categories (name, daily_rate) VALUES (@name, @rate) RETURNING id",
            connection);
        command.Parameters.AddWithValue("name", $"Category {TestAccounts.NewToken()}");
        command.Parameters.AddWithValue("rate", dailyRate);

        return (long)(await command.ExecuteScalarAsync())!;
    }

    private async Task<SeededCar> InsertAvailableCarAsync(long? categoryId = null)
    {
        categoryId ??= await InsertCategoryAsync(129m);

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        long modelId;
        await using (var modelCommand = new NpgsqlCommand(
            """
            WITH make AS (INSERT INTO fleet.makes (name) VALUES (@make) RETURNING id)
            INSERT INTO fleet.models (make_id, name) SELECT id, @model FROM make RETURNING id
            """,
            connection))
        {
            modelCommand.Parameters.AddWithValue("make", $"Make {TestAccounts.NewToken()}");
            modelCommand.Parameters.AddWithValue("model", $"Model {TestAccounts.NewToken()}");
            modelId = (long)(await modelCommand.ExecuteScalarAsync())!;
        }

        await using var carCommand = new NpgsqlCommand(
            """
            INSERT INTO fleet.cars (registration_number, model_id, category_id, transmission, drivetrain,
                fuel_type, seats, mileage, status)
            VALUES (@registration, @model, @category, 'Manual', 'Fwd', 'Petrol', 5, 0, 'Available')
            RETURNING id
            """,
            connection);
        carCommand.Parameters.AddWithValue("registration", $"T{TestAccounts.NewToken()[..8]}");
        carCommand.Parameters.AddWithValue("model", modelId);
        carCommand.Parameters.AddWithValue("category", categoryId.Value);
        var carId = (long)(await carCommand.ExecuteScalarAsync())!;

        await using var scope = factory.Services.CreateAsyncScope();
        var rate = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Categories.AsNoTracking()
            .Where(category => category.Id == categoryId)
            .Select(category => category.DailyRate)
            .SingleAsync();

        return new SeededCar(carId, categoryId.Value, Transmission.Manual, rate);
    }

    private async Task SetCarStatusAsync(long carId, CarStatus status)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var changedBy = await dbContext.Users.Select(user => user.Id).FirstAsync();
        var car = await dbContext.Cars.SingleAsync(existing => existing.Id == carId);
        dbContext.CarStatusHistory.Add(
            car.ChangeStatus(
                status,
                status == CarStatus.Unavailable ? "Service" : null,
                changedBy,
                DateTimeOffset.UtcNow));
        await dbContext.SaveChangesAsync();
    }

    private async Task InsertReservationAsync(
        long carId,
        long categoryId,
        string transmission,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        ReservationStatus status)
    {
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO reservations.reservations (number, customer_id, car_id, category_id, transmission,
                start_at, end_at, daily_rate, penalty_amount, status, created_at)
            VALUES (@number, @customer, @car, @category, @transmission, @start, @end, 129, 0, @status, @start)
            """,
            connection);
        command.Parameters.AddWithValue("number", $"R-{TestAccounts.NewToken()}");
        command.Parameters.AddWithValue("customer", customer.Id);
        command.Parameters.AddWithValue("car", carId);
        command.Parameters.AddWithValue("category", categoryId);
        command.Parameters.AddWithValue("transmission", transmission);
        command.Parameters.AddWithValue("start", startAt);
        command.Parameters.AddWithValue("end", endAt);
        command.Parameters.AddWithValue("status", status.ToString());
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> CurrentUserIdAsync(HttpClient client)
    {
        var response = await client.GetAsync(new Uri($"{ApiEndpoints.AuthPrefix}/me", UriKind.Relative));
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return body.RootElement.GetProperty("id").GetInt64();
    }

    private static async Task AssertProblemCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }

    private static async Task<Dictionary<string, string[]>> ValidationCodesAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation.Failed", body.RootElement.GetProperty("code").GetString());

        return body.RootElement.GetProperty("codes").EnumerateObject().ToDictionary(
            field => field.Name,
            field => field.Value.EnumerateArray().Select(code => code.GetString()!).ToArray());
    }

    private sealed record SeededCar(long Id, long CategoryId, Transmission Transmission, decimal DailyRate);
}
