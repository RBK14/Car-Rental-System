using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Lists free cars of the same category and transmission that staff may assign as a replacement (RB-27, RB-28).
/// </summary>
internal static class ListReplacementCars
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}/replacement-cars", HandleAsync)
            .WithName("ListReplacementCars")
            .Produces<IReadOnlyList<ReplacementCarItem>>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CannotReplaceCar);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        ICarCatalog cars,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var reservation = await dbContext.Reservations.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (reservation is null)
        {
            return Errors.Reservations.NotFound.ToProblem();
        }

        if (reservation.Status is not (ReservationStatus.PendingPayment or ReservationStatus.Confirmed))
        {
            return Errors.Reservations.CannotReplaceCar.ToProblem();
        }

        var now = timeProvider.GetUtcNow();
        var blocksCar = BlockingRentals.BlocksCar(now);
        var startAt = reservation.StartAt;
        var endAt = reservation.EndAt;

        var occupiedCarIds = dbContext.Reservations.AsNoTracking()
            .Where(existing =>
                existing.Status == ReservationStatus.PendingPayment
                || existing.Status == ReservationStatus.Confirmed
                || existing.Status == ReservationStatus.CarIssued
                || existing.Status == ReservationStatus.LateReturn)
            .Where(existing => existing.StartAt < endAt && existing.EndAt > startAt)
            .Select(existing => existing.CarId);

        var blockedCarIds = dbContext.Reservations.AsNoTracking()
            .Where(blocksCar)
            .Select(existing => existing.CarId);

        var candidates = await cars.Cars
            .Where(car => car.Status == CarStatus.Available
                && car.CategoryId == reservation.CategoryId
                && car.Transmission == reservation.Transmission
                && car.Id != reservation.CarId
                && !occupiedCarIds.Contains(car.Id)
                && !blockedCarIds.Contains(car.Id))
            .OrderBy(car => car.Make)
            .ThenBy(car => car.Model)
            .ThenBy(car => car.RegistrationNumber)
            .ToListAsync(cancellationToken);

        IReadOnlyList<ReplacementCarItem> response = candidates
            .Select(car => new ReplacementCarItem(
                car.Id,
                car.RegistrationNumber,
                car.Make,
                car.Model,
                car.CategoryId,
                car.Category,
                car.Transmission,
                car.FuelType,
                car.Seats,
                car.Mileage,
                car.PhotoUrl))
            .ToList();

        return TypedResults.Ok(response);
    }
}
