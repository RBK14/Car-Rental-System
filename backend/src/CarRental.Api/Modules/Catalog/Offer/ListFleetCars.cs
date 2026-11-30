using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// The cars the rental has, without a rental period: every car not retired from the fleet, with its daily rate. Public.
/// </summary>
/// <remarks>
/// A temporarily unavailable car is listed too: it is still part of the fleet, only not rentable right now. Whether a
/// car is free in a period is up to the search (<c>GET /api/catalog/cars</c>).
/// </remarks>
internal static class ListFleetCars
{
    /// <summary>Sort fields of the fleet list. By default by price, cheapest first; the id keeps the order stable.</summary>
    private static readonly SortMap<CatalogCar> CarSorts = new SortMap<CatalogCar>(car => car.Id)
        .Add("price", car => car.DailyRate)
        .Add("make", car => car.Make)
        .Add("model", car => car.Model)
        .Add("seats", car => car.Seats)
        .Default("price");

    /// <summary>Sort fields of the fleet list, for <see cref="ListFleetCarsQueryValidator"/>.</summary>
    public static ISortFields Sorts => CarSorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/fleet", HandleAsync)
            .WithName("ListFleetCars")
            .WithValidation<ListFleetCarsQuery>();

    private static async Task<Ok<PagedResult<FeaturedCarResponse>>> HandleAsync(
        [AsParameters] ListFleetCarsQuery query,
        ICarCatalog catalog,
        CancellationToken cancellationToken)
    {
        var cars = catalog.Cars.Where(car => car.Status != CarStatus.Retired);

        var page = await cars.ToPagedAsync(query, CarSorts, cancellationToken);

        return TypedResults.Ok(page.Map(FeaturedCarResponse.From));
    }
}
