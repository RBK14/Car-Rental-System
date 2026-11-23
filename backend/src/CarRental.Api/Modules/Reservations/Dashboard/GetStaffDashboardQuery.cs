using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Reservations.Dashboard;

/// <summary>
/// Query parameters of <c>GET /api/staff/dashboard</c>. "Today" is the business day computed by the server
/// (<c>BusinessCalendar</c>), not sent by the client.
/// </summary>
/// <param name="Limit">Maximum items per short list; default 10, max 50.</param>
internal sealed record GetStaffDashboardQuery(
    [FromQuery(Name = "limit")] int Limit = GetStaffDashboard.DefaultLimit);
