namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Body of <c>PATCH /api/staff/reservations/{id}/notes</c>.
/// </summary>
/// <param name="Notes">New notes; blank or null clears them.</param>
internal sealed record UpdateReservationNotesRequest(string? Notes);
