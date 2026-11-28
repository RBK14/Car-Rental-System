using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Cars of every status, optionally filtered by a search phrase (registration number, make or model,
/// case-insensitive), status, category, make, model, transmission and fuel type.
/// </summary>
internal static class ListCars
{
    /// <summary>
    /// Sort fields of the car list. By default by registration number; the id keeps the order stable.
    /// </summary>
    private static readonly SortMap<CarQueries.CarRow> CarSorts = new SortMap<CarQueries.CarRow>(car => car.Id)
        .Add("registrationNumber", car => car.RegistrationNumber)
        .Add("make", car => car.Make)
        .Add("model", car => car.Model)
        .Add("category", car => car.Category)
        .Add("seats", car => car.Seats)
        .Add("mileage", car => car.Mileage)
        .Default("registrationNumber");

    /// <summary>Sort fields of the car list, for <see cref="ListCarsQueryValidator"/>.</summary>
    public static ISortFields Sorts => CarSorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("ListCars")
            .WithValidation<ListCarsQuery>();

    private static async Task<Ok<PagedResult<CarResponse>>> HandleAsync(
        [AsParameters] ListCarsQuery query,
        AppDbContext dbContext,
        IPriceList priceList,
        IRentalStatus rentalStatus,
        CancellationToken cancellationToken)
    {
        var cars = Filter(dbContext.Cars.AsNoTracking(), query);

        var page = await CarQueries.ToRows(cars, priceList).ToPagedAsync(query, CarSorts, cancellationToken);

        return TypedResults.Ok(await CarQueries.ToResponsesAsync(page, rentalStatus, cancellationToken));
    }

    private static IQueryable<Car> Filter(IQueryable<Car> cars, ListCarsQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = LikePattern.Contains(query.Search);
            cars = cars.Where(car =>
                EF.Functions.ILike(car.RegistrationNumber, pattern, LikePattern.EscapeCharacter)
                || EF.Functions.ILike(car.Model.Name, pattern, LikePattern.EscapeCharacter)
                || EF.Functions.ILike(car.Model.Make.Name, pattern, LikePattern.EscapeCharacter));
        }

        if (query.Status is { } status)
        {
            cars = cars.Where(car => car.Status == status);
        }

        if (query.CategoryId is { } categoryId)
        {
            cars = cars.Where(car => car.CategoryId == categoryId);
        }

        if (query.MakeId is { } makeId)
        {
            cars = cars.Where(car => car.Model.MakeId == makeId);
        }

        if (query.ModelId is { } modelId)
        {
            cars = cars.Where(car => car.ModelId == modelId);
        }

        if (query.Transmission is { } transmission)
        {
            cars = cars.Where(car => car.Transmission == transmission);
        }

        if (query.FuelType is { } fuelType)
        {
            cars = cars.Where(car => car.FuelType == fuelType);
        }

        return cars;
    }
}
