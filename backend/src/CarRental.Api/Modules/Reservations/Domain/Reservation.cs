using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Domain;

using ErrorOr;

namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Reservation (table <c>reservations</c>). The car, category and customer from other modules are referenced by identifiers only.
/// </summary>
internal sealed class Reservation
{
    private readonly List<Payment> _payments = [];
    private readonly List<HandoverProtocol> _handoverProtocols = [];
    private readonly List<ReservationHistory> _history = [];

    private Reservation()
    {
    }

    public long Id { get; private set; }

    /// <summary>
    /// Sequence-based number, e.g. <c>R-2026-000123</c>.
    /// </summary>
    public string Number { get; private set; } = null!;

    public long CustomerId { get; private set; }

    /// <summary>
    /// Assigned car, initially the one chosen by the customer; staff may replace it before handover
    /// (recorded in <see cref="History"/>). Together with <see cref="CategoryId"/> and <see cref="Transmission"/>
    /// it forms a composite foreign key to <c>cars</c>.
    /// </summary>
    public long CarId { get; private set; }

    /// <summary>
    /// Guaranteed category; the assigned car may be replaced only with one of the same category.
    /// </summary>
    public long CategoryId { get; private set; }

    /// <summary>
    /// Guaranteed transmission; the assigned car may be replaced only with one with the same transmission.
    /// </summary>
    public Transmission Transmission { get; private set; }

    public DateTimeOffset StartAt { get; private set; }

    public DateTimeOffset EndAt { get; private set; }

    /// <summary>
    /// Daily rate at the time of booking; later price list changes do not affect it.
    /// </summary>
    public decimal DailyRate { get; private set; }

    /// <summary>
    /// Number of days; generated column computed by PostgreSQL.
    /// </summary>
    public int Days { get; private set; }

    /// <summary>
    /// Total price; generated column computed by PostgreSQL.
    /// </summary>
    public decimal TotalPrice { get; private set; }

    /// <summary>
    /// Penalty entered manually by staff when extending a late return; 0 when none.
    /// </summary>
    public decimal PenaltyAmount { get; private set; }

    public string? PenaltyReason { get; private set; }

    public ReservationStatus Status { get; private set; }

    public string? Notes { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Optimistic concurrency token (<c>xmin</c>).
    /// </summary>
    public uint Version { get; private set; }

    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    public IReadOnlyCollection<HandoverProtocol> HandoverProtocols => _handoverProtocols.AsReadOnly();

    public IReadOnlyCollection<ReservationHistory> History => _history.AsReadOnly();

    /// <summary>
    /// Outstanding amount: total price plus any penalty minus the sum of recorded payments (RB-29).
    /// Requires <see cref="Payments"/> to be loaded.
    /// </summary>
    public decimal Balance => TotalPrice + PenaltyAmount - _payments.Sum(payment => payment.Amount);

    /// <summary>
    /// Creates a reservation awaiting payment with a frozen daily rate and a <see cref="ReservationEvent.Created"/>
    /// history entry. Times are stored in UTC.
    /// </summary>
    public static ErrorOr<Reservation> Create(
        string number,
        long customerId,
        long carId,
        long categoryId,
        Transmission transmission,
        decimal dailyRate,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        DateTimeOffset now,
        long actorId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);

        var startUtc = startAt.ToUniversalTime();
        var endUtc = endAt.ToUniversalTime();
        var nowUtc = now.ToUniversalTime();

        if (startUtc < nowUtc)
        {
            return Errors.Reservations.StartInPast;
        }

        if (endUtc <= startUtc)
        {
            return Errors.Reservations.InvalidEndAt;
        }

        var reservation = new Reservation
        {
            Number = number,
            CustomerId = customerId,
            CarId = carId,
            CategoryId = categoryId,
            Transmission = transmission,
            DailyRate = dailyRate,
            StartAt = startUtc,
            EndAt = endUtc,
            PenaltyAmount = 0,
            Status = ReservationStatus.PendingPayment,
            CreatedAt = nowUtc,
        };

        reservation.Record(ReservationHistory.Created(actorId, nowUtc));

        return reservation;
    }

    /// <summary>
    /// Records a successful payment of <paramref name="amount"/>. From <see cref="ReservationStatus.PendingPayment"/>
    /// the reservation becomes <see cref="ReservationStatus.Confirmed"/> (RB-14); later top-ups only add a payment
    /// and a <see cref="ReservationEvent.Paid"/> history row without a status change.
    /// </summary>
    public ErrorOr<Success> Pay(decimal amount, long actorId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(amount, 0);

        if (Status is ReservationStatus.Cancelled or ReservationStatus.NoShow)
        {
            return Errors.Reservations.CannotPay;
        }

        var nowUtc = now.ToUniversalTime();
        _payments.Add(Payment.Create(amount, nowUtc));

        if (Status == ReservationStatus.PendingPayment)
        {
            var from = Status;
            Status = ReservationStatus.Confirmed;
            Record(ReservationHistory.Paid(from, Status, actorId, nowUtc));
        }
        else
        {
            Record(ReservationHistory.Paid(fromStatus: null, toStatus: null, actorId, nowUtc));
        }

        return Result.Success;
    }

    /// <summary>
    /// Grace period after <see cref="StartAt"/> before staff may mark a no-show (RB-16).
    /// </summary>
    public static readonly TimeSpan NoShowGracePeriod = TimeSpan.FromHours(1);

    /// <summary>
    /// Upper bound for a manually entered penalty amount (<c>numeric(10,2)</c>).
    /// </summary>
    public const decimal MaxPenaltyAmount = 100_000m;

    /// <summary>
    /// Cancels the reservation before the car is issued (RB-08, RB-22). Does not reverse payments (RB-23).
    /// </summary>
    public ErrorOr<Success> Cancel(long actorId, DateTimeOffset now)
    {
        if (Status is not (ReservationStatus.PendingPayment or ReservationStatus.Confirmed))
        {
            return Errors.Reservations.CannotCancel;
        }

        var nowUtc = now.ToUniversalTime();
        var from = Status;
        Status = ReservationStatus.Cancelled;
        Record(ReservationHistory.Cancelled(from, actorId, nowUtc));

        return Result.Success;
    }

    /// <summary>
    /// Issues the car for a confirmed reservation (RB-09), records an issue protocol and an
    /// <see cref="ReservationEvent.Issued"/> history entry.
    /// </summary>
    public ErrorOr<Success> Issue(
        int mileage,
        int energyLevel,
        string? note,
        long actorId,
        DateTimeOffset now)
    {
        if (Status != ReservationStatus.Confirmed)
        {
            return Errors.Reservations.CannotIssue;
        }

        var nowUtc = now.ToUniversalTime();
        _handoverProtocols.Add(HandoverProtocol.Create(
            HandoverKind.Issue, mileage, energyLevel, note, actorId, nowUtc));
        Status = ReservationStatus.CarIssued;
        Record(ReservationHistory.Issued(actorId, nowUtc));

        return Result.Success;
    }

    /// <summary>
    /// Returns the car from an active rental (RB-10, RB-30). Return mileage must be at least the issue mileage.
    /// Requires <see cref="HandoverProtocols"/> to be loaded.
    /// </summary>
    public ErrorOr<Success> Return(
        int mileage,
        int energyLevel,
        string? note,
        long actorId,
        DateTimeOffset now)
    {
        if (Status is not (ReservationStatus.CarIssued or ReservationStatus.LateReturn))
        {
            return Errors.Reservations.CannotReturn;
        }

        var issue = _handoverProtocols.SingleOrDefault(protocol => protocol.Kind == HandoverKind.Issue)
            ?? throw new InvalidOperationException("An issued reservation must have an issue protocol.");
        if (mileage < issue.Mileage)
        {
            return Errors.Reservations.InvalidReturnMileage;
        }

        var nowUtc = now.ToUniversalTime();
        var from = Status;
        _handoverProtocols.Add(HandoverProtocol.Create(
            HandoverKind.Return, mileage, energyLevel, note, actorId, nowUtc));
        Status = ReservationStatus.Completed;
        Record(ReservationHistory.Returned(from, actorId, nowUtc));

        return Result.Success;
    }

    /// <summary>
    /// Marks a late return after the planned end (RB-16). Allowed only from <see cref="ReservationStatus.CarIssued"/>.
    /// </summary>
    public ErrorOr<Success> MarkLate(long actorId, DateTimeOffset now)
    {
        if (Status != ReservationStatus.CarIssued)
        {
            return Errors.Reservations.CannotMarkLate;
        }

        var nowUtc = now.ToUniversalTime();
        if (nowUtc <= EndAt)
        {
            return Errors.Reservations.ReturnNotYetDue;
        }

        Status = ReservationStatus.LateReturn;
        Record(ReservationHistory.MarkedLate(actorId, nowUtc));

        return Result.Success;
    }

    /// <summary>
    /// Marks a no-show at the earliest one hour after the planned start (RB-16).
    /// Allowed only from <see cref="ReservationStatus.Confirmed"/>.
    /// </summary>
    public ErrorOr<Success> MarkNoShow(long actorId, DateTimeOffset now)
    {
        if (Status != ReservationStatus.Confirmed)
        {
            return Errors.Reservations.CannotMarkNoShow;
        }

        var nowUtc = now.ToUniversalTime();
        if (nowUtc < StartAt + NoShowGracePeriod)
        {
            return Errors.Reservations.NoShowTooEarly;
        }

        Status = ReservationStatus.NoShow;
        Record(ReservationHistory.MarkedNoShow(actorId, nowUtc));

        return Result.Success;
    }

    /// <summary>
    /// Replaces the assigned car before issue with another of the same category and transmission (RB-17, RB-28).
    /// The price does not change. Category and transmission of the new car are supplied by the caller (from the
    /// catalog) and compared with the reservation guarantee; the composite foreign key is the final guard.
    /// </summary>
    public ErrorOr<Success> ReplaceCar(
        long newCarId,
        long newCategoryId,
        Transmission newTransmission,
        long actorId,
        DateTimeOffset now)
    {
        if (Status is not (ReservationStatus.PendingPayment or ReservationStatus.Confirmed))
        {
            return Errors.Reservations.CannotReplaceCar;
        }

        if (newCarId == CarId || newCategoryId != CategoryId || newTransmission != Transmission)
        {
            return Errors.Reservations.InvalidReplacementCar;
        }

        var nowUtc = now.ToUniversalTime();
        var oldCarId = CarId;
        CarId = newCarId;
        Record(ReservationHistory.CarReplaced(oldCarId, newCarId, actorId, nowUtc));

        return Result.Success;
    }

    /// <summary>
    /// Extends the rental end while the return is late (RB-17). Restores <see cref="ReservationStatus.CarIssued"/>
    /// (RB-31). An optional penalty is added through <see cref="AddPenalty"/> and recorded on the same history row.
    /// </summary>
    public ErrorOr<Success> ExtendTerm(
        DateTimeOffset newEndAt,
        decimal? penaltyAmount,
        string? penaltyReason,
        long actorId,
        DateTimeOffset now)
    {
        if (Status != ReservationStatus.LateReturn)
        {
            return Errors.Reservations.CannotExtendTerm;
        }

        var nowUtc = now.ToUniversalTime();
        var newEndUtc = newEndAt.ToUniversalTime();

        if (newEndUtc <= EndAt)
        {
            return Errors.Reservations.TermShorteningNotAllowed;
        }

        if (newEndUtc <= nowUtc)
        {
            return Errors.Reservations.ExtendedEndInPast;
        }

        decimal? recordedPenalty = null;
        string? recordedReason = null;
        if (penaltyAmount is not null || !string.IsNullOrWhiteSpace(penaltyReason))
        {
            var penalty = AddPenalty(penaltyAmount, penaltyReason);
            if (penalty.IsError)
            {
                return penalty.Errors;
            }

            recordedPenalty = penalty.Value.Amount;
            recordedReason = penalty.Value.Reason;
        }

        var oldEndAt = EndAt;
        EndAt = newEndUtc;
        Status = ReservationStatus.CarIssued;
        Record(ReservationHistory.TermExtended(
            oldEndAt, newEndUtc, recordedPenalty, recordedReason, actorId, nowUtc));

        return Result.Success;
    }

    /// <summary>
    /// Replaces staff notes. A blank value clears the notes.
    /// </summary>
    public void UpdateNotes(string? notes) =>
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

    /// <summary>
    /// Adds a manually entered late-return penalty (RB-17). Amounts accumulate; the reason is replaced with the
    /// latest. History is written by <see cref="ExtendTerm"/> on the same <see cref="ReservationEvent.TermExtended"/>
    /// row — there is no separate penalty event in the schema.
    /// </summary>
    private ErrorOr<(decimal Amount, string Reason)> AddPenalty(decimal? amount, string? reason)
    {
        if (amount is null)
        {
            return Errors.Reservations.PenaltyAmountRequired;
        }

        var value = amount.Value;
        if (value <= 0 || value > MaxPenaltyAmount || decimal.Round(value, 2) != value)
        {
            return Errors.Reservations.InvalidPenaltyAmount;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Errors.Reservations.PenaltyReasonRequired;
        }

        var trimmed = reason.Trim();
        if (trimmed.Length > 500)
        {
            return Errors.Reservations.PenaltyReasonTooLong;
        }

        PenaltyAmount += value;
        PenaltyReason = trimmed;
        return (value, trimmed);
    }

    /// <summary>
    /// Appends a history entry so it is saved with the reservation in the same <c>SaveChanges</c>.
    /// </summary>
    private void Record(ReservationHistory entry) => _history.Add(entry);
}
