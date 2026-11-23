using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations;

internal sealed class CarAvailability(AppDbContext dbContext, ICarCatalog cars, TimeProvider timeProvider)
    : ICarAvailability
{
    // The statuses are written into the SQL as literals, not parameters, so the condition matches the WHERE of the
    // partial GiST index behind ex_reservations_car_period and PostgreSQL can use it for the overlap check.
    private static readonly string ActiveStatusesSql =
        string.Join(", ", ReservationStatuses.Active.Select(status => $"'{status}'"));

    /// <summary>
    /// Cars with an active reservation whose period overlaps [{0}, {1}). Uses the generated period column, which EF does
    /// not map, and the &amp;&amp; operator, which the GiST index supports. Internal for the test that checks the index is used.
    /// </summary>
    internal static readonly string OverlappingCarIdsSql = $$"""
        SELECT car_id AS "Value"
        FROM {{ReservationsSchema.Name}}.reservations
        WHERE status IN ({{ActiveStatusesSql}})
          AND period && tstzrange({0}, {1}, '[)')
        """;

    public IQueryable<long> FindAvailableCarIds(DateTimeOffset from, DateTimeOffset to)
    {
        // PostgreSQL timestamptz parameters accept only the zero offset.
        var fromUtc = from.ToUniversalTime();
        var toUtc = to.ToUniversalTime();

        var overlappingCarIds = dbContext.Database.SqlQueryRaw<long>(OverlappingCarIdsSql, fromUtc, toUtc);

        var blockedCarIds = dbContext.Reservations.AsNoTracking()
            .Where(BlockingRentals.BlocksCar(timeProvider.GetUtcNow()))
            .Select(reservation => reservation.CarId);

        return cars.Cars
            .Where(car => car.Status == CarStatus.Available
                && !overlappingCarIds.Contains(car.Id)
                && !blockedCarIds.Contains(car.Id))
            .Select(car => car.Id);
    }

    public int GetRentalDays(DateTimeOffset from, DateTimeOffset to) => PricePolicy.Days(from, to);
}
