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
}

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
