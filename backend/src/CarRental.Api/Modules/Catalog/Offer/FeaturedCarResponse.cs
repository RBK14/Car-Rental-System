using CarRental.Api.Modules.Catalog.Cars;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// A car of the offer without a rental period (featured cars on the home page, the fleet list): the car fields of the
/// search results without the price of a period. Registration number, mileage and fleet status are staff data and are
/// not shown.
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
internal sealed record FeaturedCarResponse(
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
    decimal DailyRate)
{
    public static FeaturedCarResponse From(CatalogCar car) => new(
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
        car.DailyRate);
}
