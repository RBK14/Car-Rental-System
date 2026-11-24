using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Options of the car search filters. Categories and makes come from the offer (cars not retired from the fleet), so
/// no option leads to an empty list only because nobody can ever rent such a car.
/// </summary>
/// <param name="Categories">Categories with cars in the offer, in alphabetical order.</param>
/// <param name="Makes">Makes with cars in the offer, in alphabetical order.</param>
/// <param name="Transmissions">Every transmission.</param>
/// <param name="Drivetrains">Every drivetrain.</param>
/// <param name="FuelTypes">Every fuel type.</param>
/// <param name="MinDailyRate">Lowest daily rate of <paramref name="Categories"/>, in PLN; 0 when the offer is empty.</param>
/// <param name="MaxDailyRate">Highest daily rate of <paramref name="Categories"/>, in PLN; 0 when the offer is empty.</param>
internal sealed record CatalogFiltersResponse(
    IReadOnlyList<CatalogFilterCategoryResponse> Categories,
    IReadOnlyList<CatalogFilterMakeResponse> Makes,
    IReadOnlyList<Transmission> Transmissions,
    IReadOnlyList<Drivetrain> Drivetrains,
    IReadOnlyList<FuelType> FuelTypes,
    decimal MinDailyRate,
    decimal MaxDailyRate);

/// <summary>
/// A category option of the search filters.
/// </summary>
/// <param name="Id">Category id.</param>
/// <param name="Name">Display name.</param>
/// <param name="DailyRate">Current daily rate, in PLN.</param>
internal sealed record CatalogFilterCategoryResponse(long Id, string Name, decimal DailyRate);

/// <summary>
/// A make option of the search filters.
/// </summary>
/// <param name="Id">Make id.</param>
/// <param name="Name">Name of the make.</param>
internal sealed record CatalogFilterMakeResponse(long Id, string Name);
