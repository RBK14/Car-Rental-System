namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Car issue or return protocol (table <c>handover_protocols</c>, unique <c>(reservation_id, kind)</c>).
/// The car is determined by <c>reservations.car_id</c>.
/// </summary>
internal sealed class HandoverProtocol
{
    public const int MinEnergyLevel = 0;

    public const int MaxEnergyLevel = 100;

    private HandoverProtocol()
    {
    }

    public long Id { get; private set; }

    public long ReservationId { get; private set; }

    public HandoverKind Kind { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public int Mileage { get; private set; }

    /// <summary>
    /// Fuel or battery level in percent (0–100).
    /// </summary>
    public int EnergyLevel { get; private set; }

    public string? Note { get; private set; }

    /// <summary>
    /// Staff member identifier (Identity module).
    /// </summary>
    public long PerformedBy { get; private set; }

    /// <summary>
    /// Creates an issue or return protocol. Times are stored in UTC. A blank note is stored as <see langword="null"/>.
    /// </summary>
    public static HandoverProtocol Create(
        HandoverKind kind,
        int mileage,
        int energyLevel,
        string? note,
        long performedBy,
        DateTimeOffset occurredAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(mileage);
        ArgumentOutOfRangeException.ThrowIfLessThan(energyLevel, MinEnergyLevel);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(energyLevel, MaxEnergyLevel);

        return new HandoverProtocol
        {
            Kind = kind,
            Mileage = mileage,
            EnergyLevel = energyLevel,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            PerformedBy = performedBy,
            OccurredAt = occurredAt.ToUniversalTime(),
        };
    }
}
