using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Domain;

using ErrorOr;

namespace CarRental.UnitTests.Modules.Reservations.Domain;

public class ReservationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset EndAt = StartAt.AddDays(2);

    [Fact]
    public void Create_SetsPendingPaymentAndRecordsCreatedHistory()
    {
        var result = Create();

        Assert.False(result.IsError);
        var reservation = result.Value;
        Assert.Equal("R-2026-000001", reservation.Number);
        Assert.Equal(11, reservation.CustomerId);
        Assert.Equal(22, reservation.CarId);
        Assert.Equal(33, reservation.CategoryId);
        Assert.Equal(Transmission.Automatic, reservation.Transmission);
        Assert.Equal(129m, reservation.DailyRate);
        Assert.Equal(StartAt, reservation.StartAt);
        Assert.Equal(EndAt, reservation.EndAt);
        Assert.Equal(ReservationStatus.PendingPayment, reservation.Status);
        Assert.Equal(0m, reservation.PenaltyAmount);
        Assert.Equal(Now, reservation.CreatedAt);

        var entry = Assert.Single(reservation.History);
        Assert.Equal(ReservationEvent.Created, entry.Event);
        Assert.Null(entry.FromStatus);
        Assert.Equal(ReservationStatus.PendingPayment, entry.ToStatus);
        Assert.Equal(11, entry.ChangedBy);
        Assert.Equal(Now, entry.ChangedAt);
    }

    [Fact]
    public void Create_NormalizesTimesToUtc()
    {
        var warsaw = TimeSpan.FromHours(1);
        var startLocal = new DateTimeOffset(2026, 12, 1, 11, 0, 0, warsaw);
        var endLocal = new DateTimeOffset(2026, 12, 3, 11, 0, 0, warsaw);
        var nowLocal = new DateTimeOffset(2026, 12, 1, 10, 0, 0, warsaw);

        var reservation = Create(startAt: startLocal, endAt: endLocal, now: nowLocal).Value;

        Assert.Equal(TimeSpan.Zero, reservation.StartAt.Offset);
        Assert.Equal(TimeSpan.Zero, reservation.EndAt.Offset);
        Assert.Equal(TimeSpan.Zero, reservation.CreatedAt.Offset);
        Assert.Equal(startLocal.ToUniversalTime(), reservation.StartAt);
        Assert.Equal(endLocal.ToUniversalTime(), reservation.EndAt);
        Assert.Equal(nowLocal.ToUniversalTime(), reservation.CreatedAt);
    }

    [Fact]
    public void Create_WhenStartInPast_ReturnsStartInPast()
    {
        var result = Create(startAt: Now.AddMinutes(-1), endAt: Now.AddDays(1));

        Assert.Equal(Errors.Reservations.StartInPast, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WhenEndNotAfterStart_ReturnsInvalidEndAt()
    {
        var result = Create(startAt: StartAt, endAt: StartAt);

        Assert.Equal(Errors.Reservations.InvalidEndAt, Assert.Single(result.Errors));
    }

    private static ErrorOr<Reservation> Create(
        DateTimeOffset? startAt = null,
        DateTimeOffset? endAt = null,
        DateTimeOffset? now = null) =>
        Reservation.Create(
            "R-2026-000001",
            customerId: 11,
            carId: 22,
            categoryId: 33,
            Transmission.Automatic,
            dailyRate: 129m,
            startAt ?? StartAt,
            endAt ?? EndAt,
            now ?? Now,
            actorId: 11);
}
