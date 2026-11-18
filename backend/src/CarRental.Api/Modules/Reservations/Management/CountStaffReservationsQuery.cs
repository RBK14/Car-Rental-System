using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Query parameters of <c>GET /api/staff/reservations/counts</c>: the same search and term filters as the list,
/// without status (counts are broken down by status).
/// </summary>
/// <param name="Search">
/// Case-insensitive fragment of the reservation number or of the customer's first name, last name or e-mail.
/// </param>
/// <param name="From">Only reservations whose term overlaps <c>[from, to)</c>; open-ended when <c>to</c> is omitted.</param>
/// <param name="To">Only reservations whose term overlaps <c>[from, to)</c>; open-ended when <c>from</c> is omitted.</param>
internal sealed record CountStaffReservationsQuery(
    [FromQuery(Name = "search")] string? Search = null,
    [FromQuery(Name = "from")] DateTimeOffset? From = null,
    [FromQuery(Name = "to")] DateTimeOffset? To = null);
