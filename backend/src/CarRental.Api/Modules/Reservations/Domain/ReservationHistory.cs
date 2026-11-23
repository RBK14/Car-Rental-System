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

    /// <summary>
    /// Records car issue: from <see cref="ReservationStatus.Confirmed"/> to <see cref="ReservationStatus.CarIssued"/>.
    /// </summary>
    public static ReservationHistory Issued(
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.Issued,
            FromStatus = ReservationStatus.Confirmed,
            ToStatus = ReservationStatus.CarIssued,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };

    /// <summary>
    /// Records car return: from <see cref="ReservationStatus.CarIssued"/> or
    /// <see cref="ReservationStatus.LateReturn"/> to <see cref="ReservationStatus.Completed"/>.
    /// </summary>
    public static ReservationHistory Returned(
        ReservationStatus fromStatus,
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.Returned,
            FromStatus = fromStatus,
            ToStatus = ReservationStatus.Completed,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };

    /// <summary>
    /// Records a late return: from <see cref="ReservationStatus.CarIssued"/> to
    /// <see cref="ReservationStatus.LateReturn"/>.
    /// </summary>
    public static ReservationHistory MarkedLate(
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.MarkedLate,
            FromStatus = ReservationStatus.CarIssued,
            ToStatus = ReservationStatus.LateReturn,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };

    /// <summary>
    /// Records a no-show: from <see cref="ReservationStatus.Confirmed"/> to <see cref="ReservationStatus.NoShow"/>.
    /// </summary>
    public static ReservationHistory MarkedNoShow(
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.MarkedNoShow,
            FromStatus = ReservationStatus.Confirmed,
            ToStatus = ReservationStatus.NoShow,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };

    /// <summary>
    /// Records a car replacement before issue. Status columns stay null; only car ids are filled (RB-17, RB-28).
    /// </summary>
    public static ReservationHistory CarReplaced(
        long oldCarId,
        long newCarId,
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.CarReplaced,
            FromStatus = null,
            ToStatus = null,
            OldCarId = oldCarId,
            NewCarId = newCarId,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };

    /// <summary>
    /// Records a term extension from late return back to car issued (RB-17, RB-31). Optional penalty columns
    /// are filled together when a penalty is added.
    /// </summary>
    public static ReservationHistory TermExtended(
        DateTimeOffset oldEndAt,
        DateTimeOffset newEndAt,
        decimal? penaltyAmount,
        string? penaltyReason,
        long changedBy,
        DateTimeOffset changedAt) =>
        new()
        {
            Event = ReservationEvent.TermExtended,
            FromStatus = ReservationStatus.LateReturn,
            ToStatus = ReservationStatus.CarIssued,
            OldEndAt = oldEndAt,
            NewEndAt = newEndAt,
            PenaltyAmount = penaltyAmount,
            PenaltyReason = penaltyReason,
            ChangedBy = changedBy,
            ChangedAt = changedAt,
        };
}
