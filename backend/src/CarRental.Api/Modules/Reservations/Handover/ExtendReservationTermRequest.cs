namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Body of <c>POST /api/staff/reservations/{id}/extend</c>.
/// </summary>
internal sealed record ExtendReservationTermRequest(
    DateTimeOffset? EndAt,
    decimal? PenaltyAmount,
    string? PenaltyReason);
