using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Customers;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity;

/// <summary>
/// <see cref="ICustomerDirectory"/> backed by the users table and the Customer role.
/// </summary>
internal sealed class CustomerDirectory(AppDbContext dbContext) : ICustomerDirectory
{
    public IQueryable<long> FindMatchingIds(string? search) =>
        CustomerQueries.Customers(dbContext)
            .MatchingSearch(search)
            .Select(user => user.Id);

    public async Task<IReadOnlyList<CustomerContact>> ListAsync(
        IReadOnlyCollection<long> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await CustomerQueries.ToRows(CustomerQueries.Customers(dbContext).Where(user => ids.Contains(user.Id)))
            .Select(row => new CustomerContact(row.Id, row.FirstName, row.LastName, row.Email, row.PhoneNumber))
            .ToListAsync(cancellationToken);
    }
}
