using CarRental.Api.Modules.Reservations;

namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// A customer with their reservations, as staff see it.
/// </summary>
/// <param name="Id">User id.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="Email">E-mail address.</param>
/// <param name="PhoneNumber">Phone number, if given.</param>
/// <param name="Reservations">Reservations of the customer, newest first.</param>
internal sealed record CustomerDetailsResponse(
    long Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    IReadOnlyList<CustomerReservationSummary> Reservations);
