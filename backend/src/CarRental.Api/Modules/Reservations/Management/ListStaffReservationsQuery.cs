using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Query parameters of <c>GET /api/staff/reservations</c>: paging, sorting, search, status and term filters.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">
/// Sort fields: <c>startAt</c>, <c>endAt</c>, <c>createdAt</c>, <c>number</c>, <c>totalPrice</c>;
/// by default <c>-startAt</c>.
/// </param>
/// <param name="Search">
/// Case-insensitive fragment of the reservation number or of the customer's first name, last name or e-mail.
/// </param>
/// <param name="Status">Only reservations with this status.</param>
/// <param name="From">Only reservations whose term overlaps <c>[from, to)</c>; open-ended when <c>to</c> is omitted.</param>
/// <param name="To">Only reservations whose term overlaps <c>[from, to)</c>; open-ended when <c>from</c> is omitted.</param>
internal sealed record ListStaffReservationsQuery(
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null,
    [FromQuery(Name = "search")] string? Search = null,
    [FromQuery(Name = "status")] ReservationStatus? Status = null,
    [FromQuery(Name = "from")] DateTimeOffset? From = null,
    [FromQuery(Name = "to")] DateTimeOffset? To = null)
    : PageQuery(Page, PageSize, Sort);
