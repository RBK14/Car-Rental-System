namespace CarRental.Api.Modules.Reservations;

/// <summary>
/// Public interface of the Reservations module for the derived rental status of cars. Fleet uses it instead of
/// reading reservation tables (CRS-111).
/// </summary>
internal interface IRentalStatus
{
    /// <summary>
    /// Derived status of each of the given cars at the current time, for the day window
    /// <paramref name="from"/>..<paramref name="to"/>. Cars without a derived status are omitted.
    /// </summary>
    /// <param name="carIds">Car ids to resolve. An empty collection returns an empty dictionary.</param>
    /// <param name="from">Start of the day window (inclusive), as provided by the caller (usually the staff UI).</param>
    /// <param name="to">End of the day window (exclusive), as provided by the caller.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <remarks>
    /// Priority when a car matches more than one rule: Late return, then Rented, then Reserved.
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// Late return: a blocking rental of the car (<c>LateReturn</c>, or <c>CarIssued</c> with
    /// <c>end_at ≤ now</c>).
    /// </description>
    /// </item>
    /// <item>
    /// <description>Rented: status <c>CarIssued</c> with <c>end_at &gt; now</c>.</description>
    /// </item>
    /// <item>
    /// <description>
    /// Reserved: a <c>PendingPayment</c> or <c>Confirmed</c> reservation with
    /// <c>start_at &lt; to</c> and <c>end_at &gt; now</c> (in progress or starting today).
    /// </description>
    /// </item>
    /// </list>
    /// </remarks>
    Task<IReadOnlyDictionary<long, RentalStatus>> GetAsync(
        IReadOnlyCollection<long> carIds,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken);
}
