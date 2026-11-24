using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Query parameters of <c>GET /api/catalog/price</c>: the category and the rental period to price.
/// </summary>
/// <param name="CategoryId">Category id. Required.</param>
/// <param name="From">Pickup date and time. Required.</param>
/// <param name="To">Return date and time, later than <paramref name="From"/> (RB-02). Required.</param>
internal sealed record GetPricePreviewQuery(
    [FromQuery(Name = "categoryId")] long? CategoryId = null,
    [FromQuery(Name = "from")] DateTimeOffset? From = null,
    [FromQuery(Name = "to")] DateTimeOffset? To = null);
