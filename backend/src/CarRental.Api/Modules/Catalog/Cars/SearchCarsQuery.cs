using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// Query parameters of <c>GET /api/catalog/cars</c>: the rental period, paging, sorting and filters. Filters are
/// combined with AND.
/// </summary>
/// <param name="From">Pickup date and time. Required.</param>
/// <param name="To">Return date and time, later than <paramref name="From"/> (RB-02). Required.</param>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">Sort fields: <c>price</c>, <c>make</c>, <c>model</c>, <c>seats</c>; by default <c>price</c>.</param>
/// <param name="CategoryId">Only cars of this category.</param>
/// <param name="MakeId">Only cars of this make.</param>
/// <param name="PriceMin">Only cars whose daily rate is at least this amount, in PLN.</param>
/// <param name="PriceMax">Only cars whose daily rate is at most this amount, in PLN.</param>
/// <param name="Transmission">Only cars with this transmission.</param>
/// <param name="Seats">Only cars with at least this many seats.</param>
/// <param name="Drivetrain">Only cars with this drivetrain.</param>
/// <param name="FuelType">Only cars with this fuel type.</param>
internal sealed record SearchCarsQuery(
    [FromQuery(Name = "from")] DateTimeOffset? From = null,
    [FromQuery(Name = "to")] DateTimeOffset? To = null,
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null,
    [FromQuery(Name = "categoryId")] long? CategoryId = null,
    [FromQuery(Name = "makeId")] long? MakeId = null,
    [FromQuery(Name = "priceMin")] decimal? PriceMin = null,
    [FromQuery(Name = "priceMax")] decimal? PriceMax = null,
    [FromQuery(Name = "transmission")] Transmission? Transmission = null,
    [FromQuery(Name = "seats")] int? Seats = null,
    [FromQuery(Name = "drivetrain")] Drivetrain? Drivetrain = null,
    [FromQuery(Name = "fuelType")] FuelType? FuelType = null)
    : PageQuery(Page, PageSize, Sort);
