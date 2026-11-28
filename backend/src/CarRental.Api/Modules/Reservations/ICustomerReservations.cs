using CarRental.Api.Modules.Reservations.Domain;

namespace CarRental.Api.Modules.Reservations;

/// <summary>
/// Public interface of the Reservations module for the reservations of a single customer. Other modules use it
/// instead of reading reservation tables.
/// </summary>
internal interface ICustomerReservations
{
    /// <summary>
    /// Reservations of the customer, newest first (by start date, then id). Empty when there are none or the
    /// customer does not exist.
    /// </summary>
    Task<IReadOnlyList<CustomerReservationSummary>> ListAsync(long customerId, CancellationToken cancellationToken);

    /// <summary>
    /// Number of reservations and the date of the latest one for each of the given customers, with one query, e.g. for
    /// a page of the customer list. Customers without reservations are omitted.
    /// </summary>
    /// <param name="customerIds">Customer ids. An empty collection returns an empty dictionary.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<IReadOnlyDictionary<long, CustomerReservationStats>> GetStatsAsync(
        IReadOnlyCollection<long> customerIds,
        CancellationToken cancellationToken);
}

/// <summary>
/// How much a customer uses the rental: every reservation they made, cancelled ones included.
/// </summary>
/// <param name="Count">Number of reservations in any status.</param>
/// <param name="LastReservationAt">When the customer made their latest reservation (its creation time).</param>
internal sealed record CustomerReservationStats(int Count, DateTimeOffset LastReservationAt);

/// <summary>
/// A reservation in the list of reservations of a customer.
/// </summary>
/// <param name="Id">Reservation id.</param>
/// <param name="Number">Reservation number.</param>
/// <param name="Status">Reservation status, serialized as its name.</param>
/// <param name="StartAt">Start of the rental.</param>
/// <param name="EndAt">End of the rental.</param>
/// <param name="TotalPrice">Total price of the rental.</param>
internal sealed record CustomerReservationSummary(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    decimal TotalPrice);
