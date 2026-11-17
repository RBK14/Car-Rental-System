using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// Shared reads for the customer endpoints.
/// </summary>
internal static class CustomerQueries
{
    /// <summary>Users that have the Customer role.</summary>
    public static IQueryable<ApplicationUser> Customers(AppDbContext dbContext) =>
        dbContext.Users.AsNoTracking().Where(user => dbContext.UserRoles.Any(userRole =>
            userRole.UserId == user.Id
            && dbContext.Roles.Any(role => role.Id == userRole.RoleId && role.Name == Roles.Customer)));

    /// <summary>Projects users to the columns of the responses, so password hashes and security stamps are not loaded.</summary>
    public static IQueryable<CustomerRow> ToRows(IQueryable<ApplicationUser> users) =>
        users.Select(user => new CustomerRow
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            PhoneNumber = user.PhoneNumber,
        });

    /// <summary>
    /// Database projection of a customer. A class with settable properties rather than <see cref="CustomerListItem"/>,
    /// so EF Core can translate sorting by its properties.
    /// </summary>
    internal sealed class CustomerRow
    {
        public long Id { get; init; }

        public string FirstName { get; init; } = string.Empty;

        public string LastName { get; init; } = string.Empty;

        public string Email { get; init; } = string.Empty;

        public string? PhoneNumber { get; init; }
    }
}
