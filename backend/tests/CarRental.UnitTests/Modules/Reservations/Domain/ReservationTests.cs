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

    [Fact]
    public void Issue_FromConfirmed_SetsCarIssuedAndRecordsProtocolAndHistory()
    {
        var reservation = Confirmed();

        var result = reservation.Issue(mileage: 10_000, energyLevel: 80, note: "  Scratches  ", actorId: 7, Now.AddHours(1));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.CarIssued, reservation.Status);
        var protocol = Assert.Single(reservation.HandoverProtocols);
        Assert.Equal(HandoverKind.Issue, protocol.Kind);
        Assert.Equal(10_000, protocol.Mileage);
        Assert.Equal(80, protocol.EnergyLevel);
        Assert.Equal("Scratches", protocol.Note);
        Assert.Equal(7, protocol.PerformedBy);
        var issued = Assert.Single(reservation.History, entry => entry.Event == ReservationEvent.Issued);
        Assert.Equal(ReservationStatus.Confirmed, issued.FromStatus);
        Assert.Equal(ReservationStatus.CarIssued, issued.ToStatus);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.PendingPayment))]
    [InlineData(nameof(ReservationStatus.CarIssued))]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    public void Issue_FromDisallowedStatus_ReturnsCannotIssue(string statusName)
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.Status), Enum.Parse<ReservationStatus>(statusName));

        var result = reservation.Issue(mileage: 1, energyLevel: 50, note: null, actorId: 7, Now);

        Assert.Equal(Errors.Reservations.CannotIssue, Assert.Single(result.Errors));
        Assert.Empty(reservation.HandoverProtocols);
    }

    [Fact]
    public void Return_FromCarIssued_CompletesAndRequiresMileageAtLeastIssue()
    {
        var reservation = Confirmed();
        Assert.False(reservation.Issue(mileage: 1_000, energyLevel: 50, note: null, actorId: 7, Now).IsError);

        var result = reservation.Return(mileage: 1_050, energyLevel: 40, note: null, actorId: 7, Now.AddDays(1));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.Completed, reservation.Status);
        Assert.Equal(2, reservation.HandoverProtocols.Count);
        Assert.Contains(reservation.History, entry => entry.Event == ReservationEvent.Returned);
    }

    [Fact]
    public void Return_WhenMileageEqualsIssue_Succeeds()
    {
        var reservation = Confirmed();
        Assert.False(reservation.Issue(mileage: 1_000, energyLevel: 50, note: null, actorId: 7, Now).IsError);

        Assert.False(reservation.Return(mileage: 1_000, energyLevel: 50, note: null, actorId: 7, Now.AddDays(1)).IsError);
    }

    [Fact]
    public void Return_WhenMileageLowerThanIssue_ReturnsInvalidReturnMileage()
    {
        var reservation = Confirmed();
        Assert.False(reservation.Issue(mileage: 1_000, energyLevel: 50, note: null, actorId: 7, Now).IsError);

        var result = reservation.Return(mileage: 999, energyLevel: 50, note: null, actorId: 7, Now.AddDays(1));

        Assert.Equal(Errors.Reservations.InvalidReturnMileage, Assert.Single(result.Errors));
        Assert.Equal(ReservationStatus.CarIssued, reservation.Status);
    }

    [Fact]
    public void Return_FromLateReturn_CompletesRegardlessOfBalance()
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.TotalPrice), 100m);
        SetProperty(reservation, nameof(Reservation.Status), ReservationStatus.Confirmed);
        Assert.False(reservation.Issue(mileage: 1, energyLevel: 50, note: null, actorId: 7, Now).IsError);
        Assert.False(reservation.MarkLate(actorId: 7, EndAt.AddTicks(1)).IsError);
        Assert.Equal(100m, reservation.Balance);

        var result = reservation.Return(mileage: 2, energyLevel: 40, note: null, actorId: 7, EndAt.AddDays(1));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.Completed, reservation.Status);
        Assert.Equal(100m, reservation.Balance);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.Confirmed))]
    [InlineData(nameof(ReservationStatus.Completed))]
    public void Return_FromDisallowedStatus_ReturnsCannotReturn(string statusName)
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.Status), Enum.Parse<ReservationStatus>(statusName));

        var result = reservation.Return(mileage: 1, energyLevel: 50, note: null, actorId: 7, Now);

        Assert.Equal(Errors.Reservations.CannotReturn, Assert.Single(result.Errors));
    }

    [Fact]
    public void MarkLate_AfterEndAt_SetsLateReturn()
    {
        var reservation = Confirmed();
        Assert.False(reservation.Issue(mileage: 1, energyLevel: 50, note: null, actorId: 7, Now).IsError);

        var result = reservation.MarkLate(actorId: 7, EndAt.AddTicks(1));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.LateReturn, reservation.Status);
        var late = Assert.Single(reservation.History, entry => entry.Event == ReservationEvent.MarkedLate);
        Assert.Equal(ReservationStatus.CarIssued, late.FromStatus);
        Assert.Equal(ReservationStatus.LateReturn, late.ToStatus);
    }

    [Fact]
    public void MarkLate_AtExactEndAt_ReturnsReturnNotYetDue()
    {
        var reservation = Confirmed();
        Assert.False(reservation.Issue(mileage: 1, energyLevel: 50, note: null, actorId: 7, Now).IsError);

        var result = reservation.MarkLate(actorId: 7, EndAt);

        Assert.Equal(Errors.Reservations.ReturnNotYetDue, Assert.Single(result.Errors));
        Assert.Equal(ReservationStatus.CarIssued, reservation.Status);
    }

    [Fact]
    public void MarkLate_FromConfirmed_ReturnsCannotMarkLate()
    {
        var reservation = Confirmed();

        var result = reservation.MarkLate(actorId: 7, EndAt.AddDays(1));

        Assert.Equal(Errors.Reservations.CannotMarkLate, Assert.Single(result.Errors));
    }

    [Fact]
    public void MarkNoShow_AtStartPlusOneHour_SetsNoShow()
    {
        var reservation = Confirmed();

        var result = reservation.MarkNoShow(actorId: 7, StartAt + Reservation.NoShowGracePeriod);

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.NoShow, reservation.Status);
        var noShow = Assert.Single(reservation.History, entry => entry.Event == ReservationEvent.MarkedNoShow);
        Assert.Equal(ReservationStatus.Confirmed, noShow.FromStatus);
        Assert.Equal(ReservationStatus.NoShow, noShow.ToStatus);
    }

    [Fact]
    public void MarkNoShow_OneTickBeforeGrace_ReturnsNoShowTooEarly()
    {
        var reservation = Confirmed();

        var result = reservation.MarkNoShow(actorId: 7, StartAt + Reservation.NoShowGracePeriod - TimeSpan.FromTicks(1));

        Assert.Equal(Errors.Reservations.NoShowTooEarly, Assert.Single(result.Errors));
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public void MarkNoShow_FromPendingPayment_ReturnsCannotMarkNoShow()
    {
        var reservation = Create().Value;

        var result = reservation.MarkNoShow(actorId: 7, StartAt.AddHours(2));

        Assert.Equal(Errors.Reservations.CannotMarkNoShow, Assert.Single(result.Errors));
    }

    [Fact]
    public void UpdateNotes_TrimsOrClears()
    {
        var reservation = Create().Value;

        reservation.UpdateNotes("  Call the customer  ");
        Assert.Equal("Call the customer", reservation.Notes);

        reservation.UpdateNotes("   ");
        Assert.Null(reservation.Notes);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.PendingPayment))]
    [InlineData(nameof(ReservationStatus.Confirmed))]
    public void ReplaceCar_FromAllowedStatus_ChangesCarAndRecordsHistory(string statusName)
    {
        var reservation = Create().Value;
        if (statusName == nameof(ReservationStatus.Confirmed))
        {
            SetProperty(reservation, nameof(Reservation.TotalPrice), 10m);
            Assert.False(reservation.Pay(10m, actorId: 11, Now.AddMinutes(1)).IsError);
        }

        var result = reservation.ReplaceCar(
            newCarId: 99,
            newCategoryId: 33,
            Transmission.Automatic,
            actorId: 7,
            Now.AddMinutes(2));

        Assert.False(result.IsError);
        Assert.Equal(99, reservation.CarId);
        Assert.Equal(129m, reservation.DailyRate);
        var replaced = Assert.Single(reservation.History, entry => entry.Event == ReservationEvent.CarReplaced);
        Assert.Equal(22, replaced.OldCarId);
        Assert.Equal(99, replaced.NewCarId);
        Assert.Null(replaced.FromStatus);
        Assert.Null(replaced.ToStatus);
        Assert.Equal(7, replaced.ChangedBy);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.CarIssued))]
    [InlineData(nameof(ReservationStatus.LateReturn))]
    [InlineData(nameof(ReservationStatus.Completed))]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    [InlineData(nameof(ReservationStatus.NoShow))]
    public void ReplaceCar_FromDisallowedStatus_ReturnsCannotReplaceCar(string statusName)
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.Status), Enum.Parse<ReservationStatus>(statusName));

        var result = reservation.ReplaceCar(99, 33, Transmission.Automatic, actorId: 7, Now);

        Assert.Equal(Errors.Reservations.CannotReplaceCar, Assert.Single(result.Errors));
        Assert.Equal(22, reservation.CarId);
    }

    [Fact]
    public void ReplaceCar_WhenSameCar_ReturnsInvalidReplacementCar()
    {
        var reservation = Create().Value;

        var result = reservation.ReplaceCar(22, 33, Transmission.Automatic, actorId: 7, Now);

        Assert.Equal(Errors.Reservations.InvalidReplacementCar, Assert.Single(result.Errors));
    }

    [Fact]
    public void ReplaceCar_WhenDifferentCategory_ReturnsInvalidReplacementCar()
    {
        var reservation = Create().Value;

        var result = reservation.ReplaceCar(99, newCategoryId: 44, Transmission.Automatic, actorId: 7, Now);

        Assert.Equal(Errors.Reservations.InvalidReplacementCar, Assert.Single(result.Errors));
        Assert.Equal(22, reservation.CarId);
    }

    [Fact]
    public void ReplaceCar_WhenDifferentTransmission_ReturnsInvalidReplacementCar()
    {
        var reservation = Create().Value;

        var result = reservation.ReplaceCar(99, 33, Transmission.Manual, actorId: 7, Now);

        Assert.Equal(Errors.Reservations.InvalidReplacementCar, Assert.Single(result.Errors));
        Assert.Equal(22, reservation.CarId);
    }

    [Fact]
    public void ExtendTerm_FromLateReturn_SetsCarIssuedAndRecordsHistory()
    {
        var reservation = LateReturn();
        var newEnd = EndAt.AddDays(1);

        var result = reservation.ExtendTerm(newEnd, penaltyAmount: null, penaltyReason: null, actorId: 7, EndAt.AddHours(1));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.CarIssued, reservation.Status);
        Assert.Equal(newEnd, reservation.EndAt);
        Assert.Equal(0m, reservation.PenaltyAmount);
        var extended = Assert.Single(reservation.History, entry => entry.Event == ReservationEvent.TermExtended);
        Assert.Equal(ReservationStatus.LateReturn, extended.FromStatus);
        Assert.Equal(ReservationStatus.CarIssued, extended.ToStatus);
        Assert.Equal(EndAt, extended.OldEndAt);
        Assert.Equal(newEnd, extended.NewEndAt);
        Assert.Null(extended.PenaltyAmount);
        Assert.Null(extended.PenaltyReason);
    }

    [Fact]
    public void ExtendTerm_WithPenalty_AccumulatesAmountAndKeepsLatestReason()
    {
        var reservation = LateReturn();
        var firstEnd = EndAt.AddDays(1);
        Assert.False(reservation.ExtendTerm(
            firstEnd, 50m, "  Late return  ", actorId: 7, EndAt.AddHours(1)).IsError);
        Assert.False(reservation.MarkLate(actorId: 7, firstEnd.AddTicks(1)).IsError);

        var secondEnd = firstEnd.AddDays(1);
        var result = reservation.ExtendTerm(
            secondEnd, 25m, "Still late", actorId: 7, firstEnd.AddHours(1));

        Assert.False(result.IsError);
        Assert.Equal(75m, reservation.PenaltyAmount);
        Assert.Equal("Still late", reservation.PenaltyReason);
        Assert.Equal(ReservationStatus.CarIssued, reservation.Status);
        var last = reservation.History.Last(entry => entry.Event == ReservationEvent.TermExtended);
        Assert.Equal(25m, last.PenaltyAmount);
        Assert.Equal("Still late", last.PenaltyReason);
    }

    [Fact]
    public void ExtendTerm_FromConfirmed_ReturnsCannotExtendTerm()
    {
        var reservation = Confirmed();

        var result = reservation.ExtendTerm(EndAt.AddDays(1), null, null, actorId: 7, EndAt.AddHours(1));

        Assert.Equal(Errors.Reservations.CannotExtendTerm, Assert.Single(result.Errors));
    }

    [Fact]
    public void ExtendTerm_WhenNotLonger_ReturnsTermShorteningNotAllowed()
    {
        var reservation = LateReturn();

        var result = reservation.ExtendTerm(EndAt, null, null, actorId: 7, EndAt.AddHours(1));

        Assert.Equal(Errors.Reservations.TermShorteningNotAllowed, Assert.Single(result.Errors));
        Assert.Equal(ReservationStatus.LateReturn, reservation.Status);
    }

    [Fact]
    public void ExtendTerm_WhenNewEndInPast_ReturnsExtendedEndInPast()
    {
        var reservation = LateReturn();
        var now = EndAt.AddDays(2);

        var result = reservation.ExtendTerm(EndAt.AddDays(1), null, null, actorId: 7, now);

        Assert.Equal(Errors.Reservations.ExtendedEndInPast, Assert.Single(result.Errors));
        Assert.Equal(ReservationStatus.LateReturn, reservation.Status);
    }

    [Fact]
    public void ExtendTerm_ThenMarkLateAgain_SucceedsAfterNewEnd()
    {
        var reservation = LateReturn();
        var newEnd = EndAt.AddDays(1);
        Assert.False(reservation.ExtendTerm(newEnd, null, null, actorId: 7, EndAt.AddHours(1)).IsError);

        var result = reservation.MarkLate(actorId: 7, newEnd.AddTicks(1));

        Assert.False(result.IsError);
        Assert.Equal(ReservationStatus.LateReturn, reservation.Status);
    }

    private static Reservation Confirmed()
    {
        var reservation = Create().Value;
        SetProperty(reservation, nameof(Reservation.TotalPrice), 10m);
        Assert.False(reservation.Pay(10m, actorId: 11, Now.AddMinutes(1)).IsError);
        return reservation;
    }

    private static Reservation LateReturn()
    {
        var reservation = Confirmed();
        Assert.False(reservation.Issue(mileage: 1, energyLevel: 50, note: null, actorId: 7, Now).IsError);
        Assert.False(reservation.MarkLate(actorId: 7, EndAt.AddTicks(1)).IsError);
        return reservation;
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
