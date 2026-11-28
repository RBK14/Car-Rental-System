using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Details of one of the signed-in customer's reservations, with the assigned car and the history of operations.
/// Someone else's id returns 404.
/// </summary>
internal static class GetReservation
{
    public const string Name = "GetReservation";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName(Name)
            .Produces<ReservationDetailsResponse>()
            .ProducesErrors(Errors.Reservations.NotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        ICarCatalog cars,
        CancellationToken cancellationToken)
    {
        var reservation = await ReservationQueries.FindForCustomerAsync(
            dbContext,
            id,
            principal.GetUserId(),
            cancellationToken);
        if (reservation.IsError)
        {
            return reservation.Errors.ToProblem();
        }

        var history = await dbContext.Reservations.AsNoTracking()
            .Where(existing => existing.Id == id)
            .SelectMany(existing => existing.History)
            .OrderBy(entry => entry.ChangedAt)
            .ThenBy(entry => entry.Id)
            .Select(entry => new ReservationHistoryItem(
                entry.Event,
                entry.FromStatus,
                entry.ToStatus,
                entry.ChangedAt,
                entry.OldEndAt,
                entry.NewEndAt,
                entry.PenaltyAmount,
                entry.PenaltyReason))
            .ToListAsync(cancellationToken);

        // The foreign key keeps the car; ICarCatalog returns cars of every status, retired ones too.
        var car = await cars.FindAsync(reservation.Value.CarId, cancellationToken)
            ?? throw new InvalidOperationException($"Car {reservation.Value.CarId} of reservation {id} does not exist.");

        return TypedResults.Ok(ReservationDetailsResponse.From(
            reservation.Value,
            ReservationCarResponse.From(car),
            history));
    }
}
