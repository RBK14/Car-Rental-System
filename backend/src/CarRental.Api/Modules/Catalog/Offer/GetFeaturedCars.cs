using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Featured cars for the home page, without a rental period. Public.
/// </summary>
/// <remarks>
/// There is no "featured" flag in the fleet, so the list is derived: one available car per category (a car with a
/// photo first, then the oldest one), from the cheapest categories, at most <see cref="FeaturedCount"/> cars.
/// Availability is the stored fleet status only; whether a car is free in a period is up to the search.
/// </remarks>
internal static class GetFeaturedCars
{
    /// <summary>Maximum number of featured cars.</summary>
    public const int FeaturedCount = 3;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/featured", HandleAsync)
            .WithName("GetFeaturedCars");

    private static async Task<Ok<List<FeaturedCarResponse>>> HandleAsync(
        ICarCatalog catalog,
        CancellationToken cancellationToken)
    {
        // The fleet is small, so the choice runs on the key columns in memory; only the chosen cars are loaded whole.
        var candidates = await catalog.Cars
            .Where(car => car.Status == CarStatus.Available)
            .Select(car => new { car.Id, car.CategoryId, car.DailyRate, HasPhoto = car.PhotoPath != null })
            .ToListAsync(cancellationToken);

        var featuredIds = candidates
            .GroupBy(car => car.CategoryId)
            .Select(category => category.OrderByDescending(car => car.HasPhoto).ThenBy(car => car.Id).First())
            .OrderBy(car => car.DailyRate)
            .ThenBy(car => car.CategoryId)
            .Take(FeaturedCount)
            .Select(car => car.Id)
            .ToList();

        var cars = await catalog.Cars
            .Where(car => featuredIds.Contains(car.Id))
            .ToListAsync(cancellationToken);

        var featured = cars
            .OrderBy(car => featuredIds.IndexOf(car.Id))
            .Select(FeaturedCarResponse.From)
            .ToList();

        return TypedResults.Ok(featured);
    }
}
