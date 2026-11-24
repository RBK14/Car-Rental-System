using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// A car in the offer with its price for the period [from, to) and whether it can be rented then. Public.
/// A car that is reserved or temporarily unavailable is still returned, with <c>available: false</c>; only a car that
/// does not exist or was retired from the fleet is not found.
/// </summary>
internal static class GetCatalogCar
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName("GetCatalogCar")
            .Produces<CatalogCarDetailsResponse>()
            .ProducesErrors(Errors.Catalog.CarNotFound)
            .WithValidation<GetCatalogCarQuery>();

    private static async Task<IResult> HandleAsync(
        long id,
        [AsParameters] GetCatalogCarQuery query,
        ICarCatalog catalog,
        ICarAvailability availability,
        CancellationToken cancellationToken)
    {
        var car = await catalog.FindAsync(id, cancellationToken);
        if (car is null || car.Status == CarStatus.Retired)
        {
            return Errors.Catalog.CarNotFound.ToProblem();
        }

        // Both dates are present and in order: the validator has checked RB-02.
        var from = query.From!.Value;
        var to = query.To!.Value;

        var available = await availability.FindAvailableCarIds(from, to)
            .ContainsAsync(car.Id, cancellationToken);

        var response = new CatalogCarDetailsResponse(
            CatalogCarResponse.From(car, availability.GetRentalDays(from, to)),
            available);

        return TypedResults.Ok(response);
    }
}
