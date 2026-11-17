namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Body of <c>POST /api/reservations</c>: the chosen car, the rental term and acceptance of the terms of service.
/// </summary>
/// <param name="CarId">Preferred car; its category and transmission are guaranteed (RB-28).</param>
/// <param name="StartAt">Rental start (UTC).</param>
/// <param name="EndAt">Rental end (UTC); must be later than <paramref name="StartAt"/>.</param>
/// <param name="AcceptTerms">Must be <see langword="true"/>; not stored in the database.</param>
internal sealed record CreateReservationRequest(
    long? CarId,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    bool AcceptTerms);
