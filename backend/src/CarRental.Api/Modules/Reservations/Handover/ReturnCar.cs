using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.Modules.Reservations.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Returns the car from an active rental (RB-10). Completes the reservation even with a non-zero balance (RB-30),
/// updates <c>cars.mileage</c> through <see cref="ICarUsage"/> and optionally marks the car Unavailable for service.
/// </summary>
internal static class ReturnCar
{
    /// <summary>Unavailable reason written when a return marks the car as needing service.</summary>
    public const string ServiceReason = "Service";

    private static readonly DatabaseErrorMap ReturnErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/return", HandleAsync)
            .WithName("ReturnCar")
            .WithValidation<ReturnCarRequest>()
            .Produces<StaffReservationDetails>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CannotReturn,
                Errors.Reservations.InvalidReturnMileage,
                Errors.Reservations.ConcurrentModification,
                Errors.Fleet.CarNotFound,
                Errors.Fleet.ConcurrentModification,
                Errors.Fleet.UnavailableReasonRequired,
                Errors.Fleet.UnavailableReasonTooLong);

    private static async Task<IResult> HandleAsync(
        long id,
        ReturnCarRequest request,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICarUsage carUsage,
        ICustomerDirectory customers,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var actorId = principal.GetUserId();
        var returned = await ReservationsTransactions.InTransactionAsync(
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

                var result = reservation.Return(
                    request.Mileage!.Value,
                    request.EnergyLevel!.Value,
                    request.Note,
                    actorId,
                    timeProvider.GetUtcNow());
                if (result.IsError)
                {
                    return result.Errors;
                }

                var saved = await dbContext.TrySaveChangesAsync(ReturnErrors, attemptCancellationToken);
                if (saved.IsError)
                {
                    return saved.Errors;
                }

                var mileage = await carUsage.RecordMileageAsync(
                    reservation.CarId, request.Mileage.Value, attemptCancellationToken);
                if (mileage.IsError)
                {
                    return mileage.Errors;
                }

                if (request.RequiresService)
                {
                    var unavailable = await carUsage.MarkUnavailableAsync(
                        reservation.CarId,
                        ServiceReason,
                        actorId,
                        attemptCancellationToken);
                    if (unavailable.IsError)
                    {
                        return unavailable.Errors;
                    }
                }

                return reservation;
            },
            cancellationToken);

        if (returned.IsError)
        {
            return returned.Errors.ToProblem();
        }

        var details = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);
        return details.ToResult(response => TypedResults.Ok(response));
    }
}
