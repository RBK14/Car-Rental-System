using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// Cars that can be rented for the whole period [from, to), with their price for it, optionally filtered by category,
/// make, daily rate range, transmission, minimum number of seats, drivetrain and fuel type. Public.
/// </summary>
internal static class SearchCars
{
    /// <summary>
    /// Sort fields of the search results. By default by price, cheapest first; the id keeps the order stable.
    /// Every car is priced for the same number of days, so sorting by the daily rate sorts by the total price.
    /// </summary>
    private static readonly SortMap<CatalogCar> CarSorts = new SortMap<CatalogCar>(car => car.Id)
        .Add("price", car => car.DailyRate)
        .Add("make", car => car.Make)
        .Add("model", car => car.Model)
        .Add("seats", car => car.Seats)
        .Default("price");

    /// <summary>Sort fields of the search results, for <see cref="SearchCarsQueryValidator"/>.</summary>
    public static ISortFields Sorts => CarSorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("SearchCars")
            .WithValidation<SearchCarsQuery>();

    private static async Task<Ok<PagedResult<CatalogCarResponse>>> HandleAsync(
        [AsParameters] SearchCarsQuery query,
        ICarCatalog catalog,
        ICarAvailability availability,
        CancellationToken cancellationToken)
    {
        // Both dates are present and in order: the validator has checked RB-02.
        var from = query.From!.Value;
        var to = query.To!.Value;

        var days = availability.GetRentalDays(from, to);
        var availableCarIds = availability.FindAvailableCarIds(from, to);

        var cars = Filter(catalog.Cars.Where(car => availableCarIds.Contains(car.Id)), query);

        var page = await cars.ToPagedAsync(query, CarSorts, cancellationToken);

        return TypedResults.Ok(page.Map(car => CatalogCarResponse.From(car, days)));
    }

    private static IQueryable<CatalogCar> Filter(IQueryable<CatalogCar> cars, SearchCarsQuery query)
    {
        if (query.CategoryId is { } categoryId)
        {
            cars = cars.Where(car => car.CategoryId == categoryId);
        }

        if (query.MakeId is { } makeId)
        {
            cars = cars.Where(car => car.MakeId == makeId);
        }

        if (query.PriceMin is { } priceMin)
        {
            cars = cars.Where(car => car.DailyRate >= priceMin);
        }

        if (query.PriceMax is { } priceMax)
        {
            cars = cars.Where(car => car.DailyRate <= priceMax);
        }

        if (query.Transmission is { } transmission)
        {
            cars = cars.Where(car => car.Transmission == transmission);
        }

        if (query.Seats is { } seats)
        {
            cars = cars.Where(car => car.Seats >= seats);
        }

        if (query.Drivetrain is { } drivetrain)
        {
            cars = cars.Where(car => car.Drivetrain == drivetrain);
        }

        if (query.FuelType is { } fuelType)
        {
            cars = cars.Where(car => car.FuelType == fuelType);
        }

        return cars;
    }
}
