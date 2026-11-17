using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Query parameters of <c>GET /api/admin/categories</c>: paging and sorting.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">Sort fields: <c>name</c>, <c>dailyRate</c>; by default <c>name</c>.</param>
internal sealed record ListCategoriesQuery(
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null)
    : PageQuery(Page, PageSize, Sort);
