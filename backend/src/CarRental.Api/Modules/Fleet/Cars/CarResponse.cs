using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// A fleet car as staff see it, in the car list and the car details.
/// </summary>
/// <param name="Id">Car id.</param>
/// <param name="RegistrationNumber">Registration number, unique in the fleet.</param>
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
/// <param name="Mileage">Mileage in kilometres.</param>
/// <param name="Status">Stored status set by hand (Available, Unavailable, Retired); used by the status form and filter.</param>
/// <param name="CurrentStatus">
/// Status to display: <paramref name="Status"/> combined with the status derived from reservations (Reserved, Rented,
/// Late return), as of the time of the request.
/// </param>
/// <param name="UnavailableReason">Why the car is unavailable; set only for the <c>Unavailable</c> status.</param>
/// <param name="PhotoUrl">URL of the car photo, relative to the site root; <see langword="null"/> when the car has none.</param>
/// <param name="Equipment">Equipment of the car, in alphabetical order.</param>
internal sealed record CarResponse(
    long Id,
    string RegistrationNumber,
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
    int Mileage,
    CarStatus Status,
    FleetCarStatus CurrentStatus,
    string? UnavailableReason,
    string? PhotoUrl,
    IReadOnlyList<CarEquipmentResponse> Equipment);

/// <summary>
/// An equipment item of a car.
/// </summary>
/// <param name="Id">Equipment id.</param>
/// <param name="Name">Equipment name.</param>
internal sealed record CarEquipmentResponse(long Id, string Name);
