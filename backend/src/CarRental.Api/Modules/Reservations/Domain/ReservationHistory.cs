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
}
