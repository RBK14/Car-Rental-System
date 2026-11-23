namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Payment towards a reservation (table <c>payments</c>, unique <c>(reservation_id, paid_at)</c>).
/// The payer is always the reservation owner.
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

    /// <summary>
    /// Records a successful charge towards the reservation balance. Times are stored in UTC.
    /// </summary>
    public static Payment Create(decimal amount, DateTimeOffset paidAt)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(amount, 0);

        return new Payment
        {
            Amount = amount,
            PaidAt = paidAt.ToUniversalTime(),
        };
    }
}
