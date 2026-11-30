using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Query parameters of <c>GET /api/catalog/fleet</c>: paging and sorting.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">Sort fields: <c>price</c>, <c>make</c>, <c>model</c>, <c>seats</c>; by default <c>price</c>.</param>
internal sealed record ListFleetCarsQuery(
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null)
    : PageQuery(Page, PageSize, Sort);
