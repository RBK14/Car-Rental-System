using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// A free car of the same category and transmission that staff may assign as a replacement (RB-28).
/// </summary>
internal sealed record ReplacementCarItem(
    long Id,
    string RegistrationNumber,
    string Make,
    string Model,
    long CategoryId,
    string Category,
    Transmission Transmission,
    FuelType FuelType,
    int Seats,
    int Mileage,
    string? PhotoUrl);
