namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Car issue or return protocol (table <c>handover_protocols</c>, unique <c>(reservation_id, kind)</c>).
/// The car is determined by <c>reservations.car_id</c>.
/// </summary>
internal sealed class HandoverProtocol
{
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
}
