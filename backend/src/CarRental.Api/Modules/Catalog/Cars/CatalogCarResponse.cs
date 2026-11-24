using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// A car in the offer, as customers see it in the search results, with its price for the searched period.
/// Registration number, mileage and fleet status are staff data and are not shown.
/// </summary>
/// <param name="Id">Car id.</param>
/// <param name="MakeId">Id of the make.</param>
/// <param name="Make">Name of the make.</param>
/// <param name="ModelId">Id of the model.</param>
/// <param name="Model">Name of the model.</param>
/// <param name="CategoryId">Id of the category.</param>
/// <param name="Category">Name of the category.</param>
/// <param name="Transmission">Transmission.</param>
/// <param name="Drivetrain">Drivetrain.</param>
/// <param name="FuelType">Fuel type.</param>
/// <param name="Seats">Number of seats.</param>
/// <param name="PhotoUrl">URL of the car photo, relative to the site root; <see langword="null"/> when the car has none.</param>
/// <param name="Equipment">Equipment of the car, in alphabetical order.</param>
/// <param name="DailyRate">Daily rate of the category, in PLN.</param>
/// <param name="Days">Number of started 24-hour periods charged (at least 1).</param>
/// <param name="TotalPrice">Price of the whole rental: <paramref name="DailyRate"/> × <paramref name="Days"/>, in PLN.</param>
internal sealed record CatalogCarResponse(
    long Id,
    long MakeId,
    string Make,
    long ModelId,
    string Model,
    long CategoryId,
    string Category,
    Transmission Transmission,
    Drivetrain Drivetrain,
    FuelType FuelType,
    int Seats,
    string? PhotoUrl,
    IReadOnlyList<CatalogCarEquipmentResponse> Equipment,
    decimal DailyRate,
    int Days,
    decimal TotalPrice)
{
    public static CatalogCarResponse From(CatalogCar car, int days) => new(
        car.Id,
        car.MakeId,
        car.Make,
        car.ModelId,
        car.Model,
        car.CategoryId,
        car.Category,
        car.Transmission,
        car.Drivetrain,
        car.FuelType,
        car.Seats,
        car.PhotoUrl,
        car.Equipment.Select(item => new CatalogCarEquipmentResponse(item.Id, item.Name)).ToList(),
        car.DailyRate,
        days,
        car.DailyRate * days);
}

/// <summary>
/// A car in the offer with its price for the requested period and whether it can be rented then.
/// </summary>
/// <param name="Car">The car and its price for the period.</param>
/// <param name="Available">
/// <see langword="true"/> when the car can be rented for the whole period; <see langword="false"/> when it is reserved,
/// still out on a late rental or temporarily unavailable.
/// </param>
internal sealed record CatalogCarDetailsResponse(CatalogCarResponse Car, bool Available);

/// <summary>
/// An equipment item of a car in the offer.
/// </summary>
/// <param name="Id">Equipment id.</param>
/// <param name="Name">Equipment name.</param>
internal sealed record CatalogCarEquipmentResponse(long Id, string Name);
