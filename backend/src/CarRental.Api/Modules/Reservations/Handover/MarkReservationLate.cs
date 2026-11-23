using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Marks a late return after the planned end (RB-16).
/// </summary>
internal static class MarkReservationLate
{
    private static readonly DatabaseErrorMap LateErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/mark-late", HandleAsync)
            .WithName("MarkReservationLate")
            .Produces<StaffReservationDetails>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CannotMarkLate,
                Errors.Reservations.ReturnNotYetDue,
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

        var marked = reservation.MarkLate(principal.GetUserId(), timeProvider.GetUtcNow());
        if (marked.IsError)
        {
            return marked.Errors.ToProblem();
        }

        var saved = await dbContext.TrySaveChangesAsync(LateErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var details = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);
        return details.ToResult(response => TypedResults.Ok(response));
    }
}
