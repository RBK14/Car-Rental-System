using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.Modules.Reservations.Domain;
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
/// Public <see cref="ICarAvailability"/> port: cars free in a half-open period [from, to) (CRS-104).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CarAvailabilityTests(CarRentalApiFactory factory)
{
    // A return at 10:00 and a pickup at 10:00 must not collide.
    private static readonly DateTimeOffset ReservedFrom = new(2035, 6, 10, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ReservedTo = new(2035, 6, 12, 10, 0, 0, TimeSpan.Zero);

    // Starts the API (migrations and seeding) before a test inserts rows with plain SQL.
    private readonly IServiceProvider _services = factory.Services;

    [Fact]
    public async Task FindAvailableCarIds_PickupWhenThePreviousRentalIsReturned_IsAvailable()
    {
        var car = await InsertReservedCarAsync(ReservationStatus.Confirmed);

        Assert.True(await IsAvailableAsync(car.Id, ReservedTo, ReservedTo.AddDays(1)));
    }

    [Fact]
    public async Task FindAvailableCarIds_ReturnWhenTheNextRentalIsPickedUp_IsAvailable()
    {
        var car = await InsertReservedCarAsync(ReservationStatus.Confirmed);

        Assert.True(await IsAvailableAsync(car.Id, ReservedFrom.AddDays(-1), ReservedFrom));
    }

    // Minutes from the start of the reservation, which lasts 2880 minutes (2 days).
    [Theory]
    [InlineData(2879, 4320)]   // pickup one minute before the reservation ends
    [InlineData(-1440, 1)]     // return one minute after the reservation starts
    [InlineData(60, 120)]      // inside the reservation
    [InlineData(-1440, 4320)]  // around the reservation
    public async Task FindAvailableCarIds_OverlappingByAnyAmount_IsNotAvailable(int fromMinutes, int toMinutes)
    {
        var car = await InsertReservedCarAsync(ReservationStatus.Confirmed);

        Assert.False(await IsAvailableAsync(car.Id, ReservedFrom.AddMinutes(fromMinutes), ReservedFrom.AddMinutes(toMinutes)));
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.PendingPayment))]
    [InlineData(nameof(ReservationStatus.Confirmed))]
    [InlineData(nameof(ReservationStatus.CarIssued))]
    [InlineData(nameof(ReservationStatus.LateReturn))]
    public async Task FindAvailableCarIds_ActiveReservationInThePeriod_IsNotAvailable(string status)
    {
        var car = await InsertReservedCarAsync(Enum.Parse<ReservationStatus>(status));

        Assert.False(await IsAvailableAsync(car.Id, ReservedFrom, ReservedTo));
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.Completed))]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    [InlineData(nameof(ReservationStatus.NoShow))]
    public async Task FindAvailableCarIds_InactiveReservationInThePeriod_IsAvailable(string status)
    {
        var car = await InsertReservedCarAsync(Enum.Parse<ReservationStatus>(status));

        Assert.True(await IsAvailableAsync(car.Id, ReservedFrom, ReservedTo));
    }

    [Fact]
    public async Task FindAvailableCarIds_LateReturn_BlocksEveryLaterPeriod()
    {
        var car = await InsertReservedCarAsync(ReservationStatus.LateReturn);

        Assert.False(await IsAvailableAsync(car.Id, ReservedTo.AddYears(1), ReservedTo.AddYears(1).AddDays(1)));
    }

    [Fact]
    public async Task FindAvailableCarIds_CarIssuedPastItsEnd_BlocksEveryLaterPeriod()
    {
        var car = await InsertReservedCarAsync(ReservationStatus.CarIssued);
        var clock = new FakeTimeProvider(ReservedTo.AddHours(1));

        Assert.False(await IsAvailableAsync(car.Id, ReservedTo.AddDays(7), ReservedTo.AddDays(8), clock));
    }

    [Fact]
    public async Task FindAvailableCarIds_CarIssuedBeforeItsEnd_DoesNotBlockALaterPeriod()
    {
        var car = await InsertReservedCarAsync(ReservationStatus.CarIssued);
        var clock = new FakeTimeProvider(ReservedTo.AddHours(-1));

        Assert.True(await IsAvailableAsync(car.Id, ReservedTo.AddDays(7), ReservedTo.AddDays(8), clock));
    }

    [Theory]
    [InlineData(nameof(CarStatus.Unavailable))]
    [InlineData(nameof(CarStatus.Retired))]
    public async Task FindAvailableCarIds_CarOutOfService_IsNotAvailable(string status)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, Enum.Parse<CarStatus>(status));

        Assert.False(await IsAvailableAsync(car.Id, ReservedFrom, ReservedTo));
    }

    [Fact]
    public async Task FindAvailableCarIds_DatesWithAnOffset_AreComparedInUtc()
    {
        var car = await InsertReservedCarAsync(ReservationStatus.Confirmed);
        var offset = TimeSpan.FromHours(2);

        // 12:00+02:00 is 10:00 UTC, the moment the reservation ends.
        Assert.True(await IsAvailableAsync(car.Id, ReservedTo.ToOffset(offset), ReservedTo.AddDays(1).ToOffset(offset)));
        Assert.False(await IsAvailableAsync(
            car.Id, ReservedTo.AddMinutes(-1).ToOffset(offset), ReservedTo.AddDays(1).ToOffset(offset)));
    }

    [Theory]
    [InlineData(24 * 60, 1)]
    [InlineData((24 * 60) + 1, 2)]
    public async Task GetRentalDays_CountsStarted24HourPeriods(int minutes, int expectedDays)
    {
        await using var scope = _services.CreateAsyncScope();
        var availability = scope.ServiceProvider.GetRequiredService<ICarAvailability>();

        Assert.Equal(expectedDays, availability.GetRentalDays(ReservedFrom, ReservedFrom.AddMinutes(minutes)));
    }

    [Fact]
    public async Task OverlapQuery_UsesTheGistIndexOfTheExclusionConstraint()
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        // The table is small in tests, so a sequential scan would be cheaper; forbid it to see whether the index is usable.
        await using (var disable = new NpgsqlCommand("SET LOCAL enable_seqscan = off", connection, transaction))
        {
            await disable.ExecuteNonQueryAsync();
        }

        // EF fills {0} and {1} with its own parameters; here they become named Npgsql parameters.
        var sql = "EXPLAIN " + CarAvailability.OverlappingCarIdsSql
            .Replace("{0}", "@from", StringComparison.Ordinal)
            .Replace("{1}", "@to", StringComparison.Ordinal);
        await using var explain = new NpgsqlCommand(sql, connection, transaction);
        explain.Parameters.AddWithValue("from", ReservedFrom);
        explain.Parameters.AddWithValue("to", ReservedTo);

        var plan = new List<string>();
        await using (var reader = await explain.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                plan.Add(reader.GetString(0));
            }
        }

        Assert.Contains(plan, line => line.Contains("ex_reservations_car_period", StringComparison.Ordinal));
    }

    private async Task<ReservationTestData.SeededCar> InsertReservedCarAsync(ReservationStatus status)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), ReservedFrom, ReservedTo, status);

        return car;
    }

    private async Task<bool> IsAvailableAsync(
        long carId,
        DateTimeOffset from,
        DateTimeOffset to,
        FakeTimeProvider? clock = null)
    {
        // Without a clock the real time is used, which is years before every test period.
        if (clock is null)
        {
            return await IsAvailableAsync(factory, carId, from, to);
        }

        await using var timed = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));

        return await IsAvailableAsync(timed, carId, from, to);
    }

    private static async Task<bool> IsAvailableAsync(
        WebApplicationFactory<Program> app,
        long carId,
        DateTimeOffset from,
        DateTimeOffset to)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var availability = scope.ServiceProvider.GetRequiredService<ICarAvailability>();

        return await availability.FindAvailableCarIds(from, to).ContainsAsync(carId);
    }
}
