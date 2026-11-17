namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Reservation history entry (table <c>reservation_history</c>, unique <c>(reservation_id, changed_at)</c>).
/// One row = one operation; only the columns changed by <see cref="Event"/> are filled, enforced by a <c>CHECK</c>.
/// </summary>
internal sealed class ReservationHistory
{
    private ReservationHistory()
    {
    }

    public long Id { get; private set; }

    public long ReservationId { get; private set; }

    public ReservationEvent Event { get; private set; }

    public ReservationStatus? FromStatus { get; private set; }

    public ReservationStatus? ToStatus { get; private set; }

    public long? OldCarId { get; private set; }

    public long? NewCarId { get; private set; }

    public DateTimeOffset? OldEndAt { get; private set; }

    public DateTimeOffset? NewEndAt { get; private set; }

    public decimal? PenaltyAmount { get; private set; }

    public string? PenaltyReason { get; private set; }

    /// <summary>
    /// User who performed the operation (Identity module).
    /// </summary>
    public long ChangedBy { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    public string? Note { get; private set; }

    /// <summary>
    /// Records the creation of a reservation: no previous status, new status <see cref="ReservationStatus.PendingPayment"/>.
    /// </summary>
    public static ReservationHistory Created(long changedBy, DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.Created,
            FromStatus = null,
            ToStatus = ReservationStatus.PendingPayment,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };

    /// <summary>
    /// Records a payment. Status columns are filled only when the reservation moves
    /// <see cref="ReservationStatus.PendingPayment"/> → <see cref="ReservationStatus.Confirmed"/>;
    /// top-ups leave them null.
    /// </summary>
    public static ReservationHistory Paid(
        ReservationStatus? fromStatus,
        ReservationStatus? toStatus,
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.Paid,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };

    /// <summary>
    /// Records cancellation before issue: from <see cref="ReservationStatus.PendingPayment"/> or
    /// <see cref="ReservationStatus.Confirmed"/> to <see cref="ReservationStatus.Cancelled"/>.
    /// </summary>
    public static ReservationHistory Cancelled(
        ReservationStatus fromStatus,
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.Cancelled,
            FromStatus = fromStatus,
            ToStatus = ReservationStatus.Cancelled,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };
}
