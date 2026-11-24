namespace CarRental.Api.Modules.Reservations;

/// <summary>
/// Public interface of the Reservations module for the availability and price of cars in a rental period.
/// Catalog uses it instead of reading reservation tables or calling the pricing rules directly.
/// </summary>
internal interface ICarAvailability
{
    /// <summary>
    /// Ids of the cars that can be rented for the whole period [<paramref name="from"/>, <paramref name="to"/>).
    /// The query is not executed yet, so the caller composes it with its own query, e.g.
    /// <c>cars.Where(car => availableIds.Contains(car.Id))</c>.
    /// </summary>
    /// <param name="from">Pickup date and time. Converted to UTC.</param>
    /// <param name="to">Return date and time, later than <paramref name="from"/> (RB-02). Converted to UTC.</param>
    /// <remarks>
    /// A car is available when all of these hold:
    /// <list type="bullet">
    /// <item><description>its fleet status is <c>Available</c>;</description></item>
    /// <item>
    /// <description>
    /// no active reservation of the car overlaps the period. Periods are half-open, so a return at 10:00 and a pickup
    /// at 10:00 do not overlap;
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// the car has no blocking rental now (RB-27: <c>LateReturn</c>, or <c>CarIssued</c> past its planned end),
    /// whatever the period, because nobody knows when it will be back.
    /// </description>
    /// </item>
    /// </list>
    /// </remarks>
    IQueryable<long> FindAvailableCarIds(DateTimeOffset from, DateTimeOffset to);

    /// <summary>
    /// Number of started 24-hour periods (RB-06/07, at least 1) charged for a rental from <paramref name="from"/> to
    /// <paramref name="to"/>. The total price is the daily rate of the category multiplied by this number.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="to"/> is not later than <paramref name="from"/>; callers validate RB-02 first.
    /// </exception>
    int GetRentalDays(DateTimeOffset from, DateTimeOffset to);
}
