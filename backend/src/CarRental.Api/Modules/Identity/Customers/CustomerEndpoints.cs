using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// Customer browsing for staff: a searchable list and the details of a customer with their reservations.
/// Mapped into the staff route group, whose policy authorizes every endpoint here. Only accounts with the Customer role
/// are visible, so staff and administrator accounts are not exposed.
/// </summary>
internal static class CustomerEndpoints
{
    /// <summary>
    /// Sort fields of the customer list. By default by last name, then first name; the id keeps the order stable.
    /// </summary>
    private static readonly SortMap<CustomerRow> CustomerSorts = new SortMap<CustomerRow>(customer => customer.Id)
        .Add("lastName", customer => customer.LastName)
        .Add("firstName", customer => customer.FirstName)
        .Add("email", customer => customer.Email)
        .Default("lastName,firstName");

    /// <summary>Sort fields of the customer list, for <see cref="CustomerListQueryValidator"/>.</summary>
    public static ISortFields Sorts => CustomerSorts;

    public static RouteGroupBuilder MapCustomerEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapGet("/", ListCustomersAsync)
            .WithName("ListCustomers")
            .WithValidation<CustomerListQuery>();

        group.MapGet("/{id:long}", GetCustomerAsync)
            .WithName("GetCustomer")
            .Produces<CustomerDetailsResponse>()
            .ProducesErrors(Errors.Identity.CustomerNotFound);

        return group;
    }

    /// <summary>
    /// Customers, optionally filtered by a search phrase (first name, last name, e-mail or phone number,
    /// case-insensitive; spaces and hyphens in phone numbers are ignored).
    /// </summary>
    private static async Task<Ok<PagedResult<CustomerListItem>>> ListCustomersAsync(
        [AsParameters] CustomerListQuery query,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var customers = Customers(dbContext).MatchingSearch(query.Search, includePhoneNumber: true);

        var page = await ToRows(customers).ToPagedAsync(query, CustomerSorts, cancellationToken);

        return TypedResults.Ok(page.Map(
            row => new CustomerListItem(row.Id, row.FirstName, row.LastName, row.Email, row.PhoneNumber)));
    }

    private static async Task<IResult> GetCustomerAsync(
        long id,
        AppDbContext dbContext,
        ICustomerReservations customerReservations,
        CancellationToken cancellationToken)
    {
        var row = await ToRows(Customers(dbContext).Where(user => user.Id == id)).FirstOrDefaultAsync(cancellationToken);

        ErrorOr<CustomerDetailsResponse> customer = row is null
            ? Errors.Identity.CustomerNotFound
            : new CustomerDetailsResponse(
                row.Id,
                row.FirstName,
                row.LastName,
                row.Email,
                row.PhoneNumber,
                await customerReservations.ListAsync(id, cancellationToken));

        return customer.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>Users that have the Customer role.</summary>
    private static IQueryable<ApplicationUser> Customers(AppDbContext dbContext) =>
        dbContext.Users.AsNoTracking().Where(user => dbContext.UserRoles.Any(userRole =>
            userRole.UserId == user.Id
            && dbContext.Roles.Any(role => role.Id == userRole.RoleId && role.Name == Roles.Customer)));

    /// <summary>Projects users to the columns of the responses, so password hashes and security stamps are not loaded.</summary>
    private static IQueryable<CustomerRow> ToRows(IQueryable<ApplicationUser> users) =>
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
    private sealed class CustomerRow
    {
        public long Id { get; init; }

        public string FirstName { get; init; } = string.Empty;

        public string LastName { get; init; } = string.Empty;

        public string Email { get; init; } = string.Empty;

        public string? PhoneNumber { get; init; }
    }
}
