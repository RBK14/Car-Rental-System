namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Body of <c>POST /api/staff/reservations/{id}/replace-car</c>.
/// </summary>
internal sealed record ReplaceCarRequest(long? CarId);
