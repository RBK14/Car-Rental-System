using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Query parameters of <c>GET /api/staff/cars</c>: paging, sorting and filters. Filters are combined with AND.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">
/// Sort fields: <c>registrationNumber</c>, <c>make</c>, <c>model</c>, <c>category</c>, <c>seats</c>, <c>mileage</c>;
/// by default <c>registrationNumber</c>.
/// </param>
/// <param name="Search">Case-insensitive fragment of the registration number, make name or model name.</param>
/// <param name="Status">Only cars with this stored status.</param>
/// <param name="CategoryId">Only cars of this category.</param>
/// <param name="MakeId">Only cars of this make.</param>
/// <param name="ModelId">Only cars of this model.</param>
/// <param name="Transmission">Only cars with this transmission.</param>
/// <param name="FuelType">Only cars with this fuel type.</param>
internal sealed record ListCarsQuery(
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null,
    [FromQuery(Name = "search")] string? Search = null,
    [FromQuery(Name = "status")] CarStatus? Status = null,
    [FromQuery(Name = "categoryId")] long? CategoryId = null,
    [FromQuery(Name = "makeId")] long? MakeId = null,
    [FromQuery(Name = "modelId")] long? ModelId = null,
    [FromQuery(Name = "transmission")] Transmission? Transmission = null,
    [FromQuery(Name = "fuelType")] FuelType? FuelType = null)
    : PageQuery(Page, PageSize, Sort);
