namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Body of issue and return: mileage, fuel or battery level and an optional note.
/// </summary>
/// <param name="Mileage">Odometer reading in kilometres.</param>
/// <param name="EnergyLevel">Fuel or battery level in percent (0–100).</param>
/// <param name="Note">Optional note about the car's condition.</param>
internal sealed record HandoverProtocolRequest(
    int? Mileage,
    int? EnergyLevel,
    string? Note);
