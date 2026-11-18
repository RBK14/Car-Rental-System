using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Extends the rental end while the return is late and restores car-issued status (RB-17, RB-31).
/// </summary>
internal static class ExtendReservationTerm
{
    private static readonly DatabaseErrorMap ExtendErrors = new DatabaseErrorMap()
        .OnConstraint("ex_reservations_car_period", Errors.Reservations.Overlap)
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/extend", HandleAsync)
            .WithName("ExtendReservationTerm")
            .WithValidation<ExtendReservationTermRequest>()
            .Produces<StaffReservationDetails>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CannotExtendTerm,
                Errors.Reservations.TermShorteningNotAllowed,
                Errors.Reservations.ExtendedEndInPast,
                Errors.Reservations.Overlap,
                Errors.Reservations.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ExtendReservationTermRequest request,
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

        var extended = reservation.ExtendTerm(
            request.EndAt!.Value,
            request.PenaltyAmount,
            request.PenaltyReason,
            principal.GetUserId(),
            timeProvider.GetUtcNow());
        if (extended.IsError)
        {
            return extended.Errors.ToProblem();
        }

        var saved = await dbContext.TrySaveChangesAsync(ExtendErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var details = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);
        return details.ToResult(response => TypedResults.Ok(response));
    }
}
