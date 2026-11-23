using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Time;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations;

/// <summary>
/// <see cref="IRentalStatus"/> backed by the reservations table.
/// </summary>
internal sealed class RentalStatuses(
    AppDbContext dbContext,
    TimeProvider timeProvider,
    BusinessCalendar calendar) : IRentalStatus
{
    public async Task<IReadOnlyDictionary<long, RentalStatus>> GetAsync(
        IReadOnlyCollection<long> carIds,
        CancellationToken cancellationToken)
    {
        if (carIds.Count == 0)
        {
            return new Dictionary<long, RentalStatus>();
        }

        var now = timeProvider.GetUtcNow().ToUniversalTime();
        var endOfDay = calendar.GetDay(now).To;
        var ids = carIds as ICollection<long> ?? carIds.ToArray();
        var blocksCar = BlockingRentals.BlocksCar(now);

        var lateReturn = (await dbContext.Reservations.AsNoTracking()
                .Where(blocksCar)
                .Where(reservation => ids.Contains(reservation.CarId))
                .Select(reservation => reservation.CarId)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var rented = (await dbContext.Reservations.AsNoTracking()
                .Where(reservation =>
                    reservation.Status == ReservationStatus.CarIssued
                    && reservation.EndAt > now
                    && ids.Contains(reservation.CarId)
                    && !lateReturn.Contains(reservation.CarId))
                .Select(reservation => reservation.CarId)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var taken = new HashSet<long>(lateReturn);
        taken.UnionWith(rented);

        var reserved = await dbContext.Reservations.AsNoTracking()
            .Where(ReservationStatuses.IsBeforeIssue)
            .Where(reservation =>
                reservation.StartAt < endOfDay
                && reservation.EndAt > now
                && ids.Contains(reservation.CarId)
                && !taken.Contains(reservation.CarId))
            .Select(reservation => reservation.CarId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var result = new Dictionary<long, RentalStatus>(taken.Count + reserved.Count);
        foreach (var carId in reserved)
        {
            result[carId] = RentalStatus.Reserved;
        }

        foreach (var carId in rented)
        {
            result[carId] = RentalStatus.Rented;
        }

        foreach (var carId in lateReturn)
        {
            result[carId] = RentalStatus.LateReturn;
        }

        return result;
    }
}
