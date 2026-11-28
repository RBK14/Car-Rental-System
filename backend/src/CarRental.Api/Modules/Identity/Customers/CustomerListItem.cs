namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// A customer in the staff customer list: the data needed to find and contact the customer, and how much they use the
/// rental.
/// </summary>
/// <param name="Id">User id.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="Email">E-mail address.</param>
/// <param name="PhoneNumber">Phone number, if given.</param>
/// <param name="ReservationCount">Number of the customer's reservations in any status, cancelled ones included.</param>
/// <param name="LastReservationAt">
/// When the customer made their latest reservation; <see langword="null"/> when they have none.
/// </param>
/// <param name="OutstandingBalance">
/// How much the customer owes, in PLN: the sum of the positive balances of their issued and completed reservations.
/// 0 when they owe nothing.
/// </param>
internal sealed record CustomerListItem(
    long Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    int ReservationCount,
    DateTimeOffset? LastReservationAt,
    decimal OutstandingBalance);
