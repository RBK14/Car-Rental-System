using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Paging;

using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Query parameters of <c>GET /api/reservations/mine</c>: paging, sorting and optional status and group filters,
/// combined with AND.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page.</param>
/// <param name="Sort">
/// Sort fields: <c>startAt</c>, <c>endAt</c>, <c>createdAt</c>, <c>number</c>, <c>totalPrice</c>;
/// by default <c>-startAt</c>.
/// </param>
/// <param name="Status">Only reservations with this status.</param>
/// <param name="Group">
/// Only reservations of this tab: <c>Active</c> (pending payment, confirmed, car issued, late return), <c>History</c>
/// (completed, no-show) or <c>Cancelled</c>.
/// </param>
internal sealed record ListMyReservationsQuery(
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "pageSize")] int PageSize = PageQuery.DefaultPageSize,
    [FromQuery(Name = "sort")] string? Sort = null,
    [FromQuery(Name = "status")] ReservationStatus? Status = null,
    [FromQuery(Name = "group")] ReservationGroup? Group = null)
    : PageQuery(Page, PageSize, Sort);
