using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// Query parameters of <c>GET /api/staff/customers</c>: paging, sorting and search.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">Sort fields: <c>lastName</c>, <c>firstName</c>, <c>email</c>; by default <c>lastName,firstName</c>.</param>
/// <param name="Search">
/// Case-insensitive fragment of the first name, last name, e-mail address or phone number (spaces and hyphens in the
/// phone number are ignored).
/// </param>
internal sealed record ListCustomersQuery(
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null,
    [FromQuery(Name = "search")] string? Search = null)
    : PageQuery(Page, PageSize, Sort);
