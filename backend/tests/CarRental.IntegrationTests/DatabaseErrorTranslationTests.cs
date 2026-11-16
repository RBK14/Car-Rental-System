using CarRental.Api.Infrastructure.Persistence;
using CarRental.IntegrationTests.Infrastructure;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// Database failures raised through EF Core are returned as the mapped errors instead of exceptions.
/// </summary>
[Collection(ApiTestGroup.Name)]
public class DatabaseErrorTranslationTests(CarRentalApiFactory factory)
{
    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset EndAt = StartAt.AddDays(3);

    private static readonly Error Overlap = Error.Conflict("Reservations.Overlap", "The car is already reserved in this period.");
    private static readonly Error ConcurrentModification =
        Error.Conflict("Reservations.ConcurrentModification", "The reservation was changed by someone else.");

    private static readonly DatabaseErrorMap Errors = new DatabaseErrorMap()
        .OnConstraint("ex_reservations_car_period", Overlap)
        .OnConcurrencyConflict(ConcurrentModification);

    [Fact]
    public async Task ExclusionViolation_ReturnsMappedError()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);
        var laterId = await db.InsertReservationAsync(customerId, carId, categoryId, EndAt, EndAt.AddDays(2));
        await using var dbContext = await db.CreateDbContextAsync();

        var later = await dbContext.Reservations.SingleAsync(r => r.Id == laterId);
        dbContext.Entry(later).Property(r => r.StartAt).CurrentValue = StartAt.AddDays(1);

        var result = await dbContext.TrySaveChangesAsync(Errors);

        Assert.Equal(Overlap, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task ConcurrencyConflict_ReturnsMappedError()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        var reservationId = await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);
        await using var dbContext = await db.CreateDbContextAsync();

        var reservation = await dbContext.Reservations.SingleAsync(r => r.Id == reservationId);
        dbContext.Entry(reservation).Property(r => r.Notes).CurrentValue = "Changed";
        // As if another request had updated the row after this one read it.
        dbContext.Entry(reservation).Property(r => r.Version).OriginalValue = reservation.Version + 1;

        var result = await dbContext.TrySaveChangesAsync(Errors);

        Assert.Equal(ConcurrentModification, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task UnmappedViolation_IsRethrown()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        var reservationId = await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);
        await using var dbContext = await db.CreateDbContextAsync();

        var reservation = await dbContext.Reservations.SingleAsync(r => r.Id == reservationId);
        dbContext.Entry(reservation).Property(r => r.EndAt).CurrentValue = StartAt;

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => dbContext.TrySaveChangesAsync(Errors));

        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.CheckViolation, postgres.SqlState);
    }

    [Fact]
    public async Task Success_SavesChanges()
    {
        await using var db = await BeginAsync();
        var (customerId, categoryId, carId) = await SeedCarAsync(db);
        var reservationId = await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);
        await using var dbContext = await db.CreateDbContextAsync();

        var reservation = await dbContext.Reservations.SingleAsync(r => r.Id == reservationId);
        dbContext.Entry(reservation).Property(r => r.Notes).CurrentValue = "Changed";

        var result = await dbContext.TrySaveChangesAsync(Errors);

        Assert.False(result.IsError);
        Assert.Equal(
            "Changed",
            await db.ScalarAsync<string>("SELECT notes FROM reservations.reservations WHERE id = @id", ("id", reservationId)));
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
