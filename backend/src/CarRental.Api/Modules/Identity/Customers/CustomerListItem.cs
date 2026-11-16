namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// A customer in the staff customer list. Holds only the data needed to find and contact the customer.
/// </summary>
/// <param name="Id">User id.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="Email">E-mail address.</param>
/// <param name="PhoneNumber">Phone number, if given.</param>
internal sealed record CustomerListItem(long Id, string FirstName, string LastName, string Email, string? PhoneNumber);
