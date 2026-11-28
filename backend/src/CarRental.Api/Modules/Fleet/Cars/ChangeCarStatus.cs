using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Sets the stored status of a car and records the change with the signed-in user in the status history.
/// Any status can follow any other; asking for the status the car already has changes nothing and succeeds.
/// </summary>
internal static class ChangeCarStatus
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:long}/status", HandleAsync)
            .WithName("ChangeCarStatus")
            .WithValidation<ChangeCarStatusRequest>()
            .Produces<CarResponse>()
            .ProducesErrors(Errors.Fleet.CarNotFound, Errors.Fleet.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ChangeCarStatusRequest request,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        IPriceList priceList,
        IRentalStatus rentalStatus,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var changed = await CarStatusChange.ApplyAsync(
            dbContext,
            id,
            request.Status!.Value,
            request.Reason,
            principal.GetUserId(),
            timeProvider.GetUtcNow(),
            cancellationToken);
        if (changed.IsError)
        {
            return changed.Errors.ToProblem();
        }

        var car = await CarQueries.FindAsync(dbContext, priceList, rentalStatus, id, cancellationToken);

        return car.ToResult(response => TypedResults.Ok(response));
    }
}
