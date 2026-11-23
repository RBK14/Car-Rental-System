using CarRental.Api.Modules.Fleet.Domain;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Body of <c>PUT /api/staff/cars/{id}/status</c>: the new stored status of a car.
/// </summary>
/// <param name="Status"><c>Available</c>, <c>Unavailable</c> or <c>Retired</c>.</param>
/// <param name="Reason">Why the car is unavailable; required for <c>Unavailable</c> and ignored for the other statuses.</param>
internal sealed record ChangeCarStatusRequest(CarStatus? Status, string? Reason);
