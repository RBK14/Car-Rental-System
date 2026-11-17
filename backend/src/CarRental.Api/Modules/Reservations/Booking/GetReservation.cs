using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Details of one of the signed-in customer's reservations. Someone else's id returns 404.
/// </summary>
internal static class GetReservation
{
    public const string Name = "GetReservation";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName(Name)
            .Produces<ReservationResponse>()
            .ProducesErrors(Errors.Reservations.NotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var reservation = await ReservationQueries.FindForCustomerAsync(
            dbContext,
            id,
            principal.GetUserId(),
            cancellationToken);

        return reservation.ToResult(response => TypedResults.Ok(response));
    }
}
