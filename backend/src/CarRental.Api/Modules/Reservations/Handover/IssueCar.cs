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

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Issues the car for a confirmed reservation (RB-09). Blocked while the car has an active rental (RB-26)
/// or is unavailable/retired (UC-10 A2). The issue mileage cannot be lower than the car's recorded mileage (RT-05).
/// </summary>
internal static class IssueCar
{
    private static readonly DatabaseErrorMap IssueErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/issue", HandleAsync)
            .WithName("IssueCar")
            .WithValidation<HandoverProtocolRequest>()
            .Produces<StaffReservationDetails>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CarNotFound,
                Errors.Reservations.CannotIssue,
                Errors.Reservations.CarStillRented,
                Errors.Reservations.CarUnavailable,
                Errors.Reservations.InvalidIssueMileage,
                Errors.Reservations.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        HandoverProtocolRequest request,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var actorId = principal.GetUserId();
        var issued = await ReservationsTransactions.InTransactionAsync(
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

                // Lock every reservation of this car so a concurrent issue cannot slip past RB-26.
                await dbContext.Database
                    .SqlQueryRaw<long>(
                        $"SELECT id AS \"Value\" FROM {ReservationsSchema.Name}.reservations WHERE car_id = {{0}} FOR UPDATE",
                        reservation.CarId)
                    .ToListAsync(attemptCancellationToken);

                var stillRented = await dbContext.Reservations.AsNoTracking()
                    .Where(ReservationStatuses.IsInRental)
                    .AnyAsync(
                        existing => existing.CarId == reservation.CarId && existing.Id != reservation.Id,
                        attemptCancellationToken);
                if (stillRented)
                {
                    return Errors.Reservations.CarStillRented;
                }

                var car = await cars.FindAsync(reservation.CarId, attemptCancellationToken);
                if (car is null)
                {
                    return Errors.Reservations.CarNotFound;
                }

                if (car.Status is CarStatus.Unavailable or CarStatus.Retired)
                {
                    return Errors.Reservations.CarUnavailable;
                }

                if (request.Mileage!.Value < car.Mileage)
                {
                    return Errors.Reservations.InvalidIssueMileage;
                }

                var result = reservation.Issue(
                    request.Mileage!.Value,
                    request.EnergyLevel!.Value,
                    request.Note,
                    actorId,
                    timeProvider.GetUtcNow());
                if (result.IsError)
                {
                    return result.Errors;
                }

                var saved = await dbContext.TrySaveChangesAsync(IssueErrors, attemptCancellationToken);
                if (saved.IsError)
                {
                    return saved.Errors;
                }

                return reservation;
            },
            cancellationToken);

        if (issued.IsError)
        {
            return issued.Errors.ToProblem();
        }

        var details = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);
        return details.ToResult(response => TypedResults.Ok(response));
    }
}
