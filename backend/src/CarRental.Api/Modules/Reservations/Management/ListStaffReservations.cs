using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Paged staff reservation list, searchable by number or customer and filterable by status and term.
/// </summary>
internal static class ListStaffReservations
{
    private static readonly SortMap<StaffReservationQueries.StaffReservationRow> ReservationSorts =
        new SortMap<StaffReservationQueries.StaffReservationRow>(reservation => reservation.Id)
            .Add("startAt", reservation => reservation.StartAt)
            .Add("endAt", reservation => reservation.EndAt)
            .Add("createdAt", reservation => reservation.CreatedAt)
            .Add("number", reservation => reservation.Number)
            .Add("totalPrice", reservation => reservation.TotalPrice)
            .Default("-startAt");

    /// <summary>Sort fields of the list, for <see cref="ListStaffReservationsQueryValidator"/>.</summary>
    public static ISortFields Sorts => ReservationSorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("ListStaffReservations")
            .WithValidation<ListStaffReservationsQuery>()
            .Produces<PagedResult<StaffReservationListItem>>();

    private static async Task<Ok<PagedResult<StaffReservationListItem>>> HandleAsync(
        [AsParameters] ListStaffReservationsQuery query,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        CancellationToken cancellationToken)
    {
        var reservations = StaffReservationFilters.Apply(
            dbContext.Reservations.AsNoTracking(),
            customers,
            query.Search,
            query.From,
            query.To);

        if (query.Status is { } status)
        {
            reservations = reservations.Where(reservation => reservation.Status == status);
        }

        var page = await StaffReservationQueries.ToRows(reservations, cars.Cars)
            .ToPagedAsync(query, ReservationSorts, cancellationToken);

        var contacts = (await customers.ListAsync(
                page.Items.Select(row => row.CustomerId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(contact => contact.Id);

        return TypedResults.Ok(page.Map(row =>
        {
            var customer = contacts.TryGetValue(row.CustomerId, out var contact)
                ? StaffReservationQueries.ToCustomer(contact)
                : new StaffReservationCustomer(row.CustomerId, string.Empty, string.Empty, string.Empty, null);
            return row.ToListItem(customer);
        }));
    }
}
