using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Cancels the customer's own reservation before the car is issued (RB-08). Does not refund payments (RB-23).
/// </summary>
internal static class CancelReservation
{
    private static readonly DatabaseErrorMap CancelErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/cancel", HandleAsync)
            .WithName("CancelReservation")
            .Produces<ReservationResponse>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CannotCancel,
                Errors.Reservations.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var customerId = principal.GetUserId();
        var reservation = await dbContext.Reservations
            .Include(existing => existing.Payments)
            .FirstOrDefaultAsync(
                existing => existing.Id == id && existing.CustomerId == customerId,
                cancellationToken);
        if (reservation is null)
        {
            return Errors.Reservations.NotFound.ToProblem();
        }

        var cancelled = reservation.Cancel(customerId, timeProvider.GetUtcNow());
        if (cancelled.IsError)
        {
            return cancelled.Errors.ToProblem();
        }

        var saved = await dbContext.TrySaveChangesAsync(CancelErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Ok(ReservationQueries.ToResponse(reservation));
    }
}
