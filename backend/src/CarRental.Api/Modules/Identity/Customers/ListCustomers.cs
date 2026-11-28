using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// Customers, optionally filtered by a search phrase (first name, last name, e-mail or phone number,
/// case-insensitive; spaces and hyphens in phone numbers are ignored) and by outstanding balance, with the number of
/// reservations of each, the time of the latest one and the outstanding balance.
/// </summary>
internal static class ListCustomers
{
    /// <summary>
    /// Sort fields of the customer list. By default by last name, then first name; the id keeps the order stable.
    /// </summary>
    private static readonly SortMap<CustomerQueries.CustomerRow> CustomerSorts =
        new SortMap<CustomerQueries.CustomerRow>(customer => customer.Id)
            .Add("lastName", customer => customer.LastName)
            .Add("firstName", customer => customer.FirstName)
            .Add("email", customer => customer.Email)
            .Default("lastName,firstName");

    /// <summary>Sort fields of the customer list, for <see cref="ListCustomersQueryValidator"/>.</summary>
    public static ISortFields Sorts => CustomerSorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("ListCustomers")
            .WithValidation<ListCustomersQuery>();

    private static async Task<Ok<PagedResult<CustomerListItem>>> HandleAsync(
        [AsParameters] ListCustomersQuery query,
        AppDbContext dbContext,
        ICustomerReservations customerReservations,
        CancellationToken cancellationToken)
    {
        var customers = CustomerQueries.Customers(dbContext).MatchingSearch(query.Search, includePhoneNumber: true);

        // Filtered in the database before paging, so the page and totalCount are right.
        if (query.HasBalance is { } hasBalance)
        {
            var withBalance = customerReservations.FindCustomerIdsWithBalance();
            customers = hasBalance
                ? customers.Where(customer => withBalance.Contains(customer.Id))
                : customers.Where(customer => !withBalance.Contains(customer.Id));
        }

        var page = await CustomerQueries.ToRows(customers).ToPagedAsync(query, CustomerSorts, cancellationToken);

        // Reservations belong to the Reservations module: one call for the whole page.
        var stats = await customerReservations.GetStatsAsync(
            page.Items.Select(row => row.Id).ToArray(),
            cancellationToken);

        return TypedResults.Ok(page.Map(row =>
        {
            var customerStats = stats.GetValueOrDefault(row.Id);
            return new CustomerListItem(
                row.Id,
                row.FirstName,
                row.LastName,
                row.Email,
                row.PhoneNumber,
                customerStats?.Count ?? 0,
                customerStats?.LastReservationAt,
                customerStats?.OutstandingBalance ?? 0m);
        }));
    }
}
