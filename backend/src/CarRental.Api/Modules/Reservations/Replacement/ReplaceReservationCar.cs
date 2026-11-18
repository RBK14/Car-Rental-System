using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.Modules.Reservations.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Replaces the assigned car before issue with a free car of the same category and transmission (RB-17, RB-28).
/// </summary>
internal static class ReplaceReservationCar
{
    private static readonly DatabaseErrorMap ReplaceErrors = new DatabaseErrorMap()
        .OnConstraint("ex_reservations_car_period", Errors.Reservations.Overlap)
        .OnConstraint("fk_reservations_cars_car_category_transmission", Errors.Reservations.InvalidReplacementCar)
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/replace-car", HandleAsync)
            .WithName("ReplaceReservationCar")
            .WithValidation<ReplaceCarRequest>()
            .Produces<StaffReservationDetails>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CarNotFound,
                Errors.Reservations.CannotReplaceCar,
                Errors.Reservations.InvalidReplacementCar,
                Errors.Reservations.CarUnavailable,
                Errors.Reservations.CarStillRented,
                Errors.Reservations.Overlap,
                Errors.Reservations.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ReplaceCarRequest request,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var actorId = principal.GetUserId();
        var newCarId = request.CarId!.Value;

        var replaced = await ReservationsTransactions.InTransactionAsync(
            dbContext,
            async attemptCancellationToken =>
            {
                var locked = await dbContext.Database
                    .SqlQueryRaw<long>(
                        $"SELECT id AS \"Value\" FROM {ReservationsSchema.Name}.reservations WHERE id = {{0}} FOR UPDATE",
                        id)
                    .ToListAsync(attemptCancellationToken);
                if (locked.Count == 0)
                {
                    return Errors.Reservations.NotFound;
                }

                var reservation = await dbContext.Reservations
                    .Include(existing => existing.Payments)
                    .Include(existing => existing.HandoverProtocols)
                    .Include(existing => existing.History)
                    .SingleAsync(existing => existing.Id == id, attemptCancellationToken);

                // Lock every reservation of the replacement car so a concurrent write cannot slip past RB-26.
                await dbContext.Database
                    .SqlQueryRaw<long>(
                        $"SELECT id AS \"Value\" FROM {ReservationsSchema.Name}.reservations WHERE car_id = {{0}} FOR UPDATE",
                        newCarId)
                    .ToListAsync(attemptCancellationToken);

                var now = timeProvider.GetUtcNow();
                var blocksCar = BlockingRentals.BlocksCar(now);
                var stillRented = await dbContext.Reservations.AsNoTracking()
                    .Where(blocksCar)
                    .AnyAsync(existing => existing.CarId == newCarId, attemptCancellationToken);
                if (stillRented)
                {
                    return Errors.Reservations.CarStillRented;
                }

                var car = await cars.FindAsync(newCarId, attemptCancellationToken);
                if (car is null)
                {
                    return Errors.Reservations.CarNotFound;
                }

                if (car.Status is CarStatus.Unavailable or CarStatus.Retired)
                {
                    return Errors.Reservations.CarUnavailable;
                }

                var result = reservation.ReplaceCar(
                    car.Id,
                    car.CategoryId,
                    car.Transmission,
                    actorId,
                    now);
                if (result.IsError)
                {
                    return result.Errors;
                }

                var saved = await dbContext.TrySaveChangesAsync(ReplaceErrors, attemptCancellationToken);
                if (saved.IsError)
                {
                    return saved.Errors;
                }

                return reservation;
            },
            cancellationToken);

        if (replaced.IsError)
        {
            return replaced.Errors.ToProblem();
        }

        var details = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);
        return details.ToResult(response => TypedResults.Ok(response));
    }
}
