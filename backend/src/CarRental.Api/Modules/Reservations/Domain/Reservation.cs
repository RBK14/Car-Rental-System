using CarRental.Api.SharedKernel.Domain;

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
}
