namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Payment towards a reservation (table <c>payments</c>, unique <c>(reservation_id, paid_at)</c>).
/// The payer is always the reservation owner (UC-17).
/// </summary>
internal sealed class Payment
{
    private Payment()
    {
    }

    public long Id { get; private set; }

    public long ReservationId { get; private set; }

    public decimal Amount { get; private set; }

    public DateTimeOffset PaidAt { get; private set; }
}
