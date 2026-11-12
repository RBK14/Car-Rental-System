namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Manual car status change (table <c>car_status_history</c>, unique <c>(car_id, changed_at)</c>).
/// </summary>
internal sealed class CarStatusHistory
{
    public CarStatusHistory(
        long carId,
        CarStatus fromStatus,
        CarStatus toStatus,
        string? reason,
        long changedBy,
        DateTimeOffset changedAt)
    {
        CarId = carId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Reason = reason;
        ChangedBy = changedBy;
        ChangedAt = changedAt;
    }

    private CarStatusHistory()
    {
    }

    public long Id { get; private set; }

    public long CarId { get; private set; }

    public CarStatus FromStatus { get; private set; }

    public CarStatus ToStatus { get; private set; }

    public string? Reason { get; private set; }

    /// <summary>
    /// User identifier (Identity module).
    /// </summary>
    public long ChangedBy { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }
}
