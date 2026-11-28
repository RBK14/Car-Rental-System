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
    /// Number of reservations, the date of the latest one and the outstanding balance for each of the given customers,
    /// e.g. for a page of the customer list. Customers without reservations are omitted.
    /// </summary>
    /// <param name="customerIds">Customer ids. An empty collection returns an empty dictionary.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<IReadOnlyDictionary<long, CustomerReservationStats>> GetStatsAsync(
        IReadOnlyCollection<long> customerIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Ids of the customers with an outstanding balance (see <see cref="CustomerReservationStats.OutstandingBalance"/>).
    /// The query is not executed yet, so the caller filters its own query with it before paging, e.g.
    /// <c>customers.Where(customer =&gt; ids.Contains(customer.Id))</c>.
    /// </summary>
    IQueryable<long> FindCustomerIdsWithBalance();
}

/// <summary>
/// How much a customer uses the rental and how much they owe.
/// </summary>
/// <param name="Count">Number of reservations in any status, cancelled ones included.</param>
/// <param name="LastReservationAt">When the customer made their latest reservation (its creation time).</param>
/// <param name="OutstandingBalance">
/// Sum of the positive balances (total price + penalties − payments) of the customer's reservations whose car was
/// issued: car issued, late return or completed (RB-30). Pending and cancelled reservations are not a debt. The same
/// rule as the outstanding balances of the staff dashboard. 0 when the customer owes nothing.
/// </param>
internal sealed record CustomerReservationStats(int Count, DateTimeOffset LastReservationAt, decimal OutstandingBalance);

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
