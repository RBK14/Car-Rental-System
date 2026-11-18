using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Future and active reservations of a car, used as a warning when marking the car Unavailable.
/// </summary>
internal static class ListCarUpcomingReservations
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}/upcoming-reservations", HandleAsync)
            .WithName("ListCarUpcomingReservations")
            .Produces<IReadOnlyList<CarUpcomingReservationItem>>()
            .ProducesErrors(Errors.Fleet.CarNotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        CancellationToken cancellationToken)
    {
        if (await cars.FindAsync(id, cancellationToken) is null)
        {
            return Errors.Fleet.CarNotFound.ToProblem();
        }

        var rows = await dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                reservation.CarId == id
                && (reservation.Status == ReservationStatus.PendingPayment
                    || reservation.Status == ReservationStatus.Confirmed
                    || reservation.Status == ReservationStatus.CarIssued
                    || reservation.Status == ReservationStatus.LateReturn))
            .OrderBy(reservation => reservation.StartAt)
            .ThenBy(reservation => reservation.Id)
            .Select(reservation => new
            {
                reservation.Id,
                reservation.Number,
                reservation.Status,
                reservation.StartAt,
                reservation.EndAt,
                reservation.CustomerId,
            })
            .ToListAsync(cancellationToken);

        var contacts = (await customers.ListAsync(
                rows.Select(row => row.CustomerId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(contact => contact.Id);

        IReadOnlyList<CarUpcomingReservationItem> items = rows.Select(row =>
        {
            var customer = contacts.TryGetValue(row.CustomerId, out var contact)
                ? StaffReservationQueries.ToCustomer(contact)
                : new StaffReservationCustomer(row.CustomerId, string.Empty, string.Empty, string.Empty, null);

            return new CarUpcomingReservationItem(
                row.Id,
                row.Number,
                row.Status,
                row.StartAt,
                row.EndAt,
                customer);
        }).ToList();

        return TypedResults.Ok(items);
    }
}

/// <summary>
/// An active reservation of a car, shown when changing the car to Unavailable.
/// </summary>
internal sealed record CarUpcomingReservationItem(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    StaffReservationCustomer Customer);

/// <summary>
/// Staff car reservation lookups mapped into <c>/api/staff/cars</c> with the Reservations tag.
/// </summary>
internal static class StaffCarReservationEndpoints
{
    public static RouteGroupBuilder MapStaffCarReservationEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListCarUpcomingReservations.Map(group);

        return group;
    }
}
