using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// Query parameters of <c>GET /api/catalog/cars/{id}</c>: the rental period the price and availability are for.
/// </summary>
/// <param name="From">Pickup date and time. Required.</param>
/// <param name="To">Return date and time, later than <paramref name="From"/> (RB-02). Required.</param>
internal sealed record GetCatalogCarQuery(
    [FromQuery(Name = "from")] DateTimeOffset? From = null,
    [FromQuery(Name = "to")] DateTimeOffset? To = null);
