using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>ck_reservation_history_event_columns</c> requires the columns that belong to each event and forbids the others.
/// </summary>
[Collection(ApiTestGroup.Name)]
public class ReservationHistoryConstraintsTests(CarRentalApiFactory factory)
{
    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset EndAt = StartAt.AddDays(3);

    [Fact]
    public async Task Created_WithPendingPayment_IsAccepted()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        var id = await db.InsertHistoryAsync(
            seed.ReservationId,
            seed.CustomerId,
            ReservationEvent.Created,
            toStatus: ReservationStatus.PendingPayment);

        Assert.True(id > 0);
    }

    [Fact]
    public async Task Created_WithFromStatus_IsRejected()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertHistoryAsync(
                seed.ReservationId,
                seed.CustomerId,
                ReservationEvent.Created,
                fromStatus: ReservationStatus.PendingPayment,
                toStatus: ReservationStatus.PendingPayment));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task Paid_InitialPaymentAndTopUp_AreAccepted()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId,
            seed.CustomerId,
            ReservationEvent.Paid,
            fromStatus: ReservationStatus.PendingPayment,
            toStatus: ReservationStatus.Confirmed) > 0);
        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId,
            seed.CustomerId,
            ReservationEvent.Paid) > 0);
    }

    [Fact]
    public async Task Cancelled_FromPendingPayment_IsAccepted()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId,
            seed.CustomerId,
            ReservationEvent.Cancelled,
            fromStatus: ReservationStatus.PendingPayment,
            toStatus: ReservationStatus.Cancelled) > 0);
    }

    [Fact]
    public async Task Issued_Returned_MarkedLate_MarkedNoShow_AreAccepted()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId, seed.CustomerId, ReservationEvent.Issued,
            fromStatus: ReservationStatus.Confirmed, toStatus: ReservationStatus.CarIssued) > 0);
        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId, seed.CustomerId, ReservationEvent.MarkedLate,
            fromStatus: ReservationStatus.CarIssued, toStatus: ReservationStatus.LateReturn) > 0);
        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId, seed.CustomerId, ReservationEvent.Returned,
            fromStatus: ReservationStatus.LateReturn, toStatus: ReservationStatus.Completed) > 0);

        var other = await SeedAsync(db);
        Assert.True(await db.InsertHistoryAsync(
            other.ReservationId, other.CustomerId, ReservationEvent.MarkedNoShow,
            fromStatus: ReservationStatus.Confirmed, toStatus: ReservationStatus.NoShow) > 0);
    }

    [Fact]
    public async Task CarReplaced_WithDifferentCars_IsAccepted()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);
        var otherCarId = await db.InsertCarAsync(seed.CategoryId);

        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId,
            seed.CustomerId,
            ReservationEvent.CarReplaced,
            oldCarId: seed.CarId,
            newCarId: otherCarId) > 0);
    }

    [Fact]
    public async Task CarReplaced_WithSameCar_IsRejected()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertHistoryAsync(
                seed.ReservationId,
                seed.CustomerId,
                ReservationEvent.CarReplaced,
                oldCarId: seed.CarId,
                newCarId: seed.CarId));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task TermExtended_WithOptionalPenalty_IsAccepted()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId,
            seed.CustomerId,
            ReservationEvent.TermExtended,
            fromStatus: ReservationStatus.LateReturn,
            toStatus: ReservationStatus.CarIssued,
            oldEndAt: EndAt,
            newEndAt: EndAt.AddDays(1)) > 0);
        Assert.True(await db.InsertHistoryAsync(
            seed.ReservationId,
            seed.CustomerId,
            ReservationEvent.TermExtended,
            fromStatus: ReservationStatus.LateReturn,
            toStatus: ReservationStatus.CarIssued,
            oldEndAt: EndAt.AddDays(1),
            newEndAt: EndAt.AddDays(2),
            penaltyAmount: 50m,
            penaltyReason: "Late") > 0);
    }

    [Fact]
    public async Task TermExtended_WithPenaltyWithoutReason_IsRejected()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertHistoryAsync(
                seed.ReservationId,
                seed.CustomerId,
                ReservationEvent.TermExtended,
                fromStatus: ReservationStatus.LateReturn,
                toStatus: ReservationStatus.CarIssued,
                oldEndAt: EndAt,
                newEndAt: EndAt.AddDays(1),
                penaltyAmount: 50m));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task Issued_WithCarColumns_IsRejected()
    {
        await using var db = await BeginAsync();
        var seed = await SeedAsync(db);
        var otherCarId = await db.InsertCarAsync(seed.CategoryId);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.InsertHistoryAsync(
                seed.ReservationId,
                seed.CustomerId,
                ReservationEvent.Issued,
                fromStatus: ReservationStatus.Confirmed,
                toStatus: ReservationStatus.CarIssued,
                oldCarId: seed.CarId,
                newCarId: otherCarId));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    private Task<DatabaseScenario> BeginAsync()
    {
        _ = factory.Services;

        return DatabaseScenario.BeginAsync(factory.ConnectionString);
    }

    private static async Task<(long CustomerId, long CategoryId, long CarId, long ReservationId)> SeedAsync(
        DatabaseScenario db)
    {
        var customerId = await db.InsertCustomerAsync();
        var categoryId = await db.InsertCategoryAsync();
        var carId = await db.InsertCarAsync(categoryId);
        var reservationId = await db.InsertReservationAsync(customerId, carId, categoryId, StartAt, EndAt);

        return (customerId, categoryId, carId, reservationId);
    }
}
