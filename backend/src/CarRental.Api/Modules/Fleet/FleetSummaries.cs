using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// <see cref="IFleetSummary"/> from the fleet (<see cref="ICarCatalog"/>) and the derived statuses of the Reservations
/// module (<see cref="IRentalStatus"/>).
/// </summary>
internal sealed class FleetSummaries(ICarCatalog cars, IRentalStatus rentalStatus) : IFleetSummary
{
    public async Task<FleetSummary> GetAsync(CancellationToken cancellationToken)
    {
        var fleetCars = await cars.Cars
            .Where(car => car.Status != CarStatus.Retired)
            .Select(car => new { car.Id, car.Status, car.UnavailableReason })
            .ToListAsync(cancellationToken);

        var derived = await rentalStatus.GetAsync(fleetCars.Select(car => car.Id).ToArray(), cancellationToken);

        var counts = new Dictionary<FleetCarStatus, int>();
        var inService = 0;
        foreach (var car in fleetCars)
        {
            var status = FleetCarStatuses.Resolve(car.Status, derived.TryGetValue(car.Id, out var rental) ? rental : null);
            counts[status] = counts.GetValueOrDefault(status) + 1;

            if (status == FleetCarStatus.Unavailable
                && string.Equals(car.UnavailableReason, CarUnavailableReasons.Service, StringComparison.Ordinal))
            {
                inService++;
            }
        }

        return new FleetSummary(
            Total: fleetCars.Count,
            Available: counts.GetValueOrDefault(FleetCarStatus.Available),
            Reserved: counts.GetValueOrDefault(FleetCarStatus.Reserved),
            Rented: counts.GetValueOrDefault(FleetCarStatus.Rented),
            LateReturn: counts.GetValueOrDefault(FleetCarStatus.LateReturn),
            Unavailable: counts.GetValueOrDefault(FleetCarStatus.Unavailable),
            InService: inService);
    }
}
