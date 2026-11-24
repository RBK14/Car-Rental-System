using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Options of the car search filters: categories and makes with cars in the offer, the enum values and the range of
/// daily rates. Public; it does not depend on a rental period.
/// </summary>
internal static class GetCatalogFilters
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/filters", HandleAsync)
            .WithName("GetCatalogFilters");

    private static async Task<Ok<CatalogFiltersResponse>> HandleAsync(
        ICarCatalog catalog,
        CancellationToken cancellationToken)
    {
        // A retired car never comes back to the offer; an unavailable or reserved one does.
        var offered = catalog.Cars.Where(car => car.Status != CarStatus.Retired);

        var categories = await offered
            .Select(car => new { car.CategoryId, car.Category, car.DailyRate })
            .Distinct()
            .OrderBy(category => category.Category)
            .ThenBy(category => category.CategoryId)
            .Select(category => new CatalogFilterCategoryResponse(
                category.CategoryId, category.Category, category.DailyRate))
            .ToListAsync(cancellationToken);

        var makes = await offered
            .Select(car => new { car.MakeId, car.Make })
            .Distinct()
            .OrderBy(make => make.Make)
            .ThenBy(make => make.MakeId)
            .Select(make => new CatalogFilterMakeResponse(make.MakeId, make.Make))
            .ToListAsync(cancellationToken);

        var response = new CatalogFiltersResponse(
            categories,
            makes,
            Enum.GetValues<Transmission>(),
            Enum.GetValues<Drivetrain>(),
            Enum.GetValues<FuelType>(),
            categories.Count == 0 ? 0m : categories.Min(category => category.DailyRate),
            categories.Count == 0 ? 0m : categories.Max(category => category.DailyRate));

        return TypedResults.Ok(response);
    }
}
