using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Replaces staff notes on a reservation (RB-17). Notes are not recorded in history.
/// </summary>
internal static class UpdateReservationNotes
{
    private static readonly DatabaseErrorMap NotesErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPatch("/{id:long}/notes", HandleAsync)
            .WithName("UpdateReservationNotes")
            .WithValidation<UpdateReservationNotesRequest>()
            .Produces<StaffReservationDetails>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        UpdateReservationNotesRequest request,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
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

        reservation.UpdateNotes(request.Notes);

        var saved = await dbContext.TrySaveChangesAsync(NotesErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var details = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);
        return details.ToResult(response => TypedResults.Ok(response));
    }
}
