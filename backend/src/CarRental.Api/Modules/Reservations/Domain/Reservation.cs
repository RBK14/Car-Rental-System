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
    /// Appends a history entry so it is saved with the reservation in the same <c>SaveChanges</c>.
    /// </summary>
    private void Record(ReservationHistory entry) => _history.Add(entry);
}
