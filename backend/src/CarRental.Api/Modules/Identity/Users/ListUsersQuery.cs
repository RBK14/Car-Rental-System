using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Query parameters of <c>GET /api/admin/users</c>: paging, sorting and filters.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">Sort fields: <c>lastName</c>, <c>firstName</c>, <c>email</c>; by default <c>lastName,firstName</c>.</param>
/// <param name="Search">Case-insensitive fragment of the first name, last name or e-mail address.</param>
/// <param name="Role">Only accounts with this role: <c>Customer</c>, <c>Staff</c> or <c>Admin</c> (exact case).</param>
internal sealed record ListUsersQuery(
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null,
    [FromQuery(Name = "search")] string? Search = null,
    [FromQuery(Name = "role")] string? Role = null)
    : PageQuery(Page, PageSize, Sort);
