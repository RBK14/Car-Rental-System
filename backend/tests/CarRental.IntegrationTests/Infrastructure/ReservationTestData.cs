using System.Net;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Shared helpers for reservation endpoint tests: seed cars/reservations and assert problem responses.
/// </summary>
internal static class ReservationTestData
{
    public static readonly Uri ReservationsUri = new(ApiEndpoints.CustomerReservationsPrefix, UriKind.Relative);

    /// <summary>Unique future term per call, so tests sharing the seeded database do not overlap.</summary>
    public static (DateTimeOffset StartAt, DateTimeOffset EndAt) NewTerm()
    {
        var startAt = new DateTimeOffset(2030, 1, 1, 10, 0, 0, TimeSpan.Zero)
            .AddDays(Random.Shared.Next(0, 10_000))
            .AddMinutes(Random.Shared.Next(0, 60 * 24));

        return (startAt, startAt.AddDays(2));
    }

    public static object NewCreateBody(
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

    public static async Task<long> InsertCategoryAsync(CarRentalApiFactory factory, decimal dailyRate)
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

    public static async Task<SeededCar> InsertAvailableCarAsync(
        CarRentalApiFactory factory,
        long? categoryId = null,
        Transmission transmission = Transmission.Manual)
    {
        categoryId ??= await InsertCategoryAsync(factory, 129m);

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
            VALUES (@registration, @model, @category, @transmission, 'Fwd', 'Petrol', 5, 0, 'Available')
            RETURNING id
            """,
            connection);
        carCommand.Parameters.AddWithValue("registration", $"T{TestAccounts.NewToken()[..8]}");
        carCommand.Parameters.AddWithValue("model", modelId);
        carCommand.Parameters.AddWithValue("category", categoryId.Value);
        carCommand.Parameters.AddWithValue("transmission", transmission.ToString());
        var carId = (long)(await carCommand.ExecuteScalarAsync())!;

        await using var scope = factory.Services.CreateAsyncScope();
        var rate = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Categories.AsNoTracking()
            .Where(category => category.Id == categoryId)
            .Select(category => category.DailyRate)
            .SingleAsync();

        return new SeededCar(carId, categoryId.Value, transmission, rate);
    }

    public static async Task SetCarMileageAsync(CarRentalApiFactory factory, long carId, int mileage)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("UPDATE fleet.cars SET mileage = @mileage WHERE id = @id", connection);
        command.Parameters.AddWithValue("mileage", mileage);
        command.Parameters.AddWithValue("id", carId);
        await command.ExecuteNonQueryAsync();
    }

    public static async Task SetCarStatusAsync(CarRentalApiFactory factory, long carId, CarStatus status)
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

    public static async Task<long> InsertReservationAsync(
        CarRentalApiFactory factory,
        long carId,
        long categoryId,
        string transmission,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        ReservationStatus status,
        long? customerId = null,
        decimal dailyRate = 129m,
        decimal penaltyAmount = 0m)
    {
        customerId ??= (await TestAccounts.CreateAsync(factory.Services, Roles.Customer)).Id;
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO reservations.reservations (number, customer_id, car_id, category_id, transmission,
                start_at, end_at, daily_rate, penalty_amount, status, created_at)
            VALUES (@number, @customer, @car, @category, @transmission, @start, @end, @rate, @penalty, @status, @start)
            RETURNING id
            """,
            connection);
        command.Parameters.AddWithValue("number", $"R-{TestAccounts.NewToken()}");
        command.Parameters.AddWithValue("customer", customerId.Value);
        command.Parameters.AddWithValue("car", carId);
        command.Parameters.AddWithValue("category", categoryId);
        command.Parameters.AddWithValue("transmission", transmission);
        command.Parameters.AddWithValue("start", startAt);
        command.Parameters.AddWithValue("end", endAt);
        command.Parameters.AddWithValue("rate", dailyRate);
        command.Parameters.AddWithValue("penalty", penaltyAmount);
        command.Parameters.AddWithValue("status", status.ToString());

        return (long)(await command.ExecuteScalarAsync())!;
    }

    public static async Task<long> CurrentUserIdAsync(HttpClient client)
    {
        var response = await client.GetAsync(new Uri($"{ApiEndpoints.AuthPrefix}/me", UriKind.Relative));
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return body.RootElement.GetProperty("id").GetInt64();
    }

    public static async Task AssertProblemCodeAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }

    public static async Task<Dictionary<string, string[]>> ValidationCodesAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation.Failed", body.RootElement.GetProperty("code").GetString());

        return body.RootElement.GetProperty("codes").EnumerateObject().ToDictionary(
            field => field.Name,
            field => field.Value.EnumerateArray().Select(code => code.GetString()!).ToArray());
    }

    internal sealed record SeededCar(long Id, long CategoryId, Transmission Transmission, decimal DailyRate);
}
