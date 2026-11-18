using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations.Domain;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations;

/// <summary>
/// <see cref="IRentalStatus"/> backed by the reservations table.
/// </summary>
internal sealed class RentalStatuses(AppDbContext dbContext, TimeProvider timeProvider) : IRentalStatus
{
    public async Task<IReadOnlyDictionary<long, RentalStatus>> GetAsync(
        IReadOnlyCollection<long> carIds,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        if (carIds.Count == 0)
        {
            return new Dictionary<long, RentalStatus>();
        }

        var now = timeProvider.GetUtcNow().ToUniversalTime();
        // Reserved uses the day window end together with now; from is required by the port contract (Fleet CRS-111).
        var fromUtc = from.ToUniversalTime();
        var toUtc = to.ToUniversalTime();
        if (toUtc <= fromUtc)
        {
            return new Dictionary<long, RentalStatus>();
        }

        var ids = carIds as ICollection<long> ?? carIds.ToArray();
        var blocksCar = BlockingRentals.BlocksCar(now);

        var lateReturnIds = await dbContext.Reservations.AsNoTracking()
            .Where(blocksCar)
            .Where(reservation => ids.Contains(reservation.CarId))
            .Select(reservation => reservation.CarId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var lateReturn = lateReturnIds.ToHashSet();

        var rentedIds = await dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                reservation.Status == ReservationStatus.CarIssued
                && reservation.EndAt > now
                && ids.Contains(reservation.CarId)
                && !lateReturn.Contains(reservation.CarId))
            .Select(reservation => reservation.CarId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var rented = rentedIds.ToHashSet();
        var taken = new HashSet<long>(lateReturn);
        taken.UnionWith(rented);

        var reservedIds = await dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                (reservation.Status == ReservationStatus.PendingPayment
                    || reservation.Status == ReservationStatus.Confirmed)
                && reservation.StartAt < toUtc
                && reservation.EndAt > now
                && ids.Contains(reservation.CarId)
                && !taken.Contains(reservation.CarId))
            .Select(reservation => reservation.CarId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var result = new Dictionary<long, RentalStatus>(lateReturn.Count + rented.Count + reservedIds.Count);
        foreach (var carId in lateReturn)
        {
            result[carId] = RentalStatus.LateReturn;
        }

        foreach (var carId in rented)
        {
            result[carId] = RentalStatus.Rented;
        }

        foreach (var carId in reservedIds)
        {
            result[carId] = RentalStatus.Reserved;
        }

        return result;
    }
}
