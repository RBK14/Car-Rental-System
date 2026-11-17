using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Body of <c>POST /api/staff/cars</c> and <c>PUT /api/staff/cars/{id}</c>: the editable data of a car.
/// The status and the photo are changed by their own endpoints.
/// </summary>
/// <param name="RegistrationNumber">
/// Registration number, unique in the fleet. Saved in upper case with single spaces, so <c>wa  101aa</c> and
/// <c>WA 101AA</c> are the same number.
/// </param>
/// <param name="ModelId">Id of a model from the models lookup; the make follows from it.</param>
/// <param name="CategoryId">Id of a category.</param>
/// <param name="Transmission">Transmission.</param>
/// <param name="Drivetrain">Drivetrain.</param>
/// <param name="FuelType">Fuel type.</param>
/// <param name="Seats">Number of seats.</param>
/// <param name="Mileage">Mileage in kilometres.</param>
/// <param name="EquipmentIds">
/// Ids of items from the equipment lookup; replaces the whole equipment of the car. Absent or empty means none.
/// </param>
internal sealed record SaveCarRequest(
    string RegistrationNumber,
    long ModelId,
    long CategoryId,
    Transmission? Transmission,
    Drivetrain? Drivetrain,
    FuelType? FuelType,
    int Seats,
    int Mileage,
    IReadOnlyList<long>? EquipmentIds);
