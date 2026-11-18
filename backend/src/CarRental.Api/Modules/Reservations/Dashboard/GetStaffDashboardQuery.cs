using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Reservations.Dashboard;

/// <summary>
/// Query parameters of <c>GET /api/staff/dashboard</c>: the staff day window and the shared list limit.
/// </summary>
/// <param name="From">Start of the day window (inclusive), as provided by the frontend with its offset.</param>
/// <param name="To">End of the day window (exclusive).</param>
/// <param name="Limit">Maximum items per short list; default 10, max 50.</param>
internal sealed record GetStaffDashboardQuery(
    [FromQuery(Name = "from")] DateTimeOffset? From = null,
    [FromQuery(Name = "to")] DateTimeOffset? To = null,
    [FromQuery(Name = "limit")] int Limit = GetStaffDashboard.DefaultLimit);
