using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Cancels a reservation before the car is issued (RB-22). Does not refund payments (RB-23).
/// </summary>
internal static class CancelStaffReservation
{
    private static readonly DatabaseErrorMap CancelErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/cancel", HandleAsync)
            .WithName("CancelStaffReservation")
            .Produces<StaffReservationDetails>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CannotCancel,
                Errors.Reservations.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var reservation = await dbContext.Reservations
            .Include(existing => existing.Payments)
            .Include(existing => existing.HandoverProtocols)
            .Include(existing => existing.History)
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (reservation is null)
        {
            return Errors.Reservations.NotFound.ToProblem();
        }

        var cancelled = reservation.Cancel(principal.GetUserId(), timeProvider.GetUtcNow());
        if (cancelled.IsError)
        {
            return cancelled.Errors.ToProblem();
        }

        var saved = await dbContext.TrySaveChangesAsync(CancelErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var details = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);
        return details.ToResult(response => TypedResults.Ok(response));
    }
}
