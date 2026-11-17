using System.Reflection;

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

    [Fact]
    public void Balance_IsTotalPlusPenaltyMinusPayments()
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.TotalPrice), 200m);
        SetProperty(reservation, nameof(Reservation.PenaltyAmount), 50m);

        Assert.Equal(250m, reservation.Balance);

        Assert.False(reservation.Pay(100m, actorId: 11, Now).IsError);
        Assert.Equal(150m, reservation.Balance);
    }

    [Fact]
    public void Pay_FromPendingPayment_ConfirmsAndRecordsPaidHistory()
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.TotalPrice), 258m);

        var result = reservation.Pay(258m, actorId: 11, Now.AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Equal(0m, reservation.Balance);
        var payment = Assert.Single(reservation.Payments);
        Assert.Equal(258m, payment.Amount);
        Assert.Equal(Now.AddMinutes(1), payment.PaidAt);

        var paid = Assert.Single(reservation.History, entry => entry.Event == ReservationEvent.Paid);
        Assert.Equal(ReservationStatus.PendingPayment, paid.FromStatus);
        Assert.Equal(ReservationStatus.Confirmed, paid.ToStatus);
        Assert.Equal(11, paid.ChangedBy);
    }

    [Fact]
    public void Pay_WhenAlreadyConfirmed_AddsTopUpWithoutStatusChange()
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.TotalPrice), 100m);
        Assert.False(reservation.Pay(100m, actorId: 11, Now.AddMinutes(1)).IsError);
        SetProperty(reservation, nameof(Reservation.PenaltyAmount), 40m);

        var result = reservation.Pay(40m, actorId: 11, Now.AddMinutes(2));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Equal(0m, reservation.Balance);
        Assert.Equal(2, reservation.Payments.Count);
        var topUp = Assert.Single(reservation.History, entry =>
            entry.Event == ReservationEvent.Paid && entry.FromStatus is null);
        Assert.Null(topUp.ToStatus);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    [InlineData(nameof(ReservationStatus.NoShow))]
    public void Pay_WhenCancelledOrNoShow_ReturnsCannotPay(string statusName)
    {
        var status = Enum.Parse<ReservationStatus>(statusName);
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.Status), status);

        var result = reservation.Pay(10m, actorId: 11, Now.AddMinutes(1));

        Assert.Equal(Errors.Reservations.CannotPay, Assert.Single(result.Errors));
        Assert.Empty(reservation.Payments);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.PendingPayment))]
    [InlineData(nameof(ReservationStatus.Confirmed))]
    public void Cancel_FromAllowedStatus_SetsCancelledAndRecordsHistory(string statusName)
    {
        var status = Enum.Parse<ReservationStatus>(statusName);
        var reservation = Create().Value;
        if (status == ReservationStatus.Confirmed)
        {
            SetProperty(reservation, nameof(Reservation.TotalPrice), 10m);
            Assert.False(reservation.Pay(10m, actorId: 11, Now.AddMinutes(1)).IsError);
        }

        var result = reservation.Cancel(actorId: 11, Now.AddMinutes(2));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        var cancelled = Assert.Single(reservation.History, entry => entry.Event == ReservationEvent.Cancelled);
        Assert.Equal(status, cancelled.FromStatus);
        Assert.Equal(ReservationStatus.Cancelled, cancelled.ToStatus);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.CarIssued))]
    [InlineData(nameof(ReservationStatus.Completed))]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    [InlineData(nameof(ReservationStatus.LateReturn))]
    [InlineData(nameof(ReservationStatus.NoShow))]
    public void Cancel_FromDisallowedStatus_ReturnsCannotCancel(string statusName)
    {
        var status = Enum.Parse<ReservationStatus>(statusName);
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.Status), status);

        var result = reservation.Cancel(actorId: 11, Now.AddMinutes(1));

        Assert.Equal(Errors.Reservations.CannotCancel, Assert.Single(result.Errors));
        Assert.Equal(status, reservation.Status);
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

    private static void SetProperty<T>(Reservation reservation, string name, T value) =>
        typeof(Reservation).GetProperty(name, BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(reservation, value);
}
