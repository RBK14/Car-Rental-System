namespace CarRental.Api.Modules.Identity;

/// <summary>
/// Public read-only interface of the Identity module: customers matching a search phrase and customer contact details.
/// Reservations uses it for staff reservation search and details instead of reading identity tables.
/// </summary>
internal interface ICustomerDirectory
{
    /// <summary>
    /// Ids of customers matching <paramref name="search"/> (first name, last name or e-mail). An empty or whitespace
    /// phrase matches every customer. The query is not executed yet, so the caller composes it into a larger filter.
    /// </summary>
    IQueryable<long> FindMatchingIds(string? search);

    /// <summary>
    /// Contact details of the customers with the given ids. Missing ids are omitted.
    /// </summary>
    Task<IReadOnlyList<CustomerContact>> ListAsync(
        IReadOnlyCollection<long> ids,
        CancellationToken cancellationToken);
}

/// <summary>
/// Customer contact details as other modules see them.
/// </summary>
/// <param name="Id">Customer id.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="Email">E-mail address.</param>
/// <param name="PhoneNumber">Phone number, or <see langword="null"/> when none is stored.</param>
internal sealed record CustomerContact(
    long Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber);
