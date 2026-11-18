namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Body of a car return: mileage, fuel or battery level, optional note and whether the car needs service.
/// </summary>
/// <param name="Mileage">Odometer reading in kilometres.</param>
/// <param name="EnergyLevel">Fuel or battery level in percent (0–100).</param>
/// <param name="Note">Optional note about the car's condition.</param>
/// <param name="RequiresService">
/// When <see langword="true"/>, the car is set Unavailable with reason "Service" through <c>ICarUsage</c>.
/// </param>
internal sealed record ReturnCarRequest(
    int? Mileage,
    int? EnergyLevel,
    string? Note,
    bool RequiresService = false);
