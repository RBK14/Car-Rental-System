using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Persistence;
using CarRental.Api.SharedKernel.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// Consistency rules enforced by PostgreSQL itself, so they hold under concurrent requests: no overlapping
/// active reservations of a car, and the assigned car matches the guaranteed category and transmission.
/// </summary>
[Collection(ApiTestGroup.Name)]
public class ReservationConstraintsTests(CarRentalApiFactory factory)
{
    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset EndAt = StartAt.AddDays(3);

    [Theory]
    [InlineData(nameof(ReservationStatus.PendingPayment))]
    [InlineData(nameof(ReservationStatus.Confirmed))]
    [InlineData(nameof(ReservationStatus.CarIssued))]
    [InlineData(nameof(ReservationStatus.LateReturn))]
    public async Task OverlappingReservation_OfActiveReservation_IsRejected(string existingStatus)
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        await db.InsertReservationAsync(
            customerId, carId, categoryId, StartAt, EndAt, Enum.Parse<ReservationStatus>(existingStatus));

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertReservationAsync(customerId, carId, categoryId, StartAt.AddDays(1), EndAt.AddDays(1)));

        Assert.Equal(PostgresErrorCodes.ExclusionViolation, exception.SqlState);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    [InlineData(nameof(ReservationStatus.Completed))]
    [InlineData(nameof(ReservationStatus.NoShow))]
    public async Task OverlappingReservation_OfInactiveReservation_IsAllowed(string existingStatus)
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        await db.InsertReservationAsync(
            customerId, carId, categoryId, StartAt, EndAt, Enum.Parse<ReservationStatus>(existingStatus));

        var reservationId = await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);

        Assert.True(reservationId > 0);
    }

    [Fact]
    public async Task BackToBackReservations_AreAllowed()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);

        var reservationId = await db.InsertReservationAsync(customerId, carId, categoryId, EndAt, EndAt.AddDays(2));

        Assert.True(reservationId > 0);
    }

    [Fact]
    public async Task OverlappingReservations_OfDifferentCars_AreAllowed()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        var otherCarId = await db.InsertCarAsync(categoryId);
        await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);

        var reservationId = await db.InsertReservationAsync(customerId, otherCarId, categoryId, StartAt, EndAt);

        Assert.True(reservationId > 0);
    }

    [Fact]
    public async Task Reservation_WithCarOfDifferentCategory_IsRejected()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, _) = await SeedCarAsync(db);
        var otherCategoryId = await db.InsertCategoryAsync();
        var otherCategoryCarId = await db.InsertCarAsync(otherCategoryId);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertReservationAsync(customerId, otherCategoryCarId, categoryId, StartAt, EndAt));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
        Assert.Equal("fk_reservations_cars_car_category_transmission", exception.ConstraintName);
    }

    [Fact]
    public async Task Reservation_WithCarOfDifferentTransmission_IsRejected()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt, transmission: Transmission.Automatic));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
        Assert.Equal("fk_reservations_cars_car_category_transmission", exception.ConstraintName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Reservation_EndingAtOrBeforeStart_IsRejected(int hoursAfterStart)
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertReservationAsync(customerId, carId, categoryId, StartAt, StartAt.AddHours(hoursAfterStart)));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
        Assert.Equal("ck_reservations_end_after_start", exception.ConstraintName);
    }

    [Fact]
    public async Task NumberSequence_ReturnsIncreasingValues()
    {
        await using var db = await BeginAsync();
        var sql = $"SELECT nextval('{ReservationsSchema.Name}.{ReservationsModelConfiguration.NumberSequence}')";

        var first = await db.ScalarAsync<long>(sql);
        var second = await db.ScalarAsync<long>(sql);

        Assert.True(second > first);
    }

    private static async Task<(long CustomerId, long CategoryId, long CarId)> SeedCarAsync(DatabaseScenario db)
    {
        var customerId = await db.InsertCustomerAsync();
        var categoryId = await db.InsertCategoryAsync();
        var carId = await db.InsertCarAsync(categoryId);

        return (customerId, categoryId, carId);
    }

    private Task<DatabaseScenario> BeginAsync()
    {
        _ = factory.Services;

        return DatabaseScenario.BeginAsync(factory.ConnectionString);
    }
}
