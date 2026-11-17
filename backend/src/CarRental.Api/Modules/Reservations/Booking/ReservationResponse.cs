using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Reservation as returned to the customer after create, pay, cancel and on GET endpoints.
/// </summary>
internal sealed record ReservationResponse(
    long Id,
    string Number,
    ReservationStatus Status,
    long CarId,
    long CategoryId,
    Transmission Transmission,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    decimal DailyRate,
    int Days,
    decimal TotalPrice,
    decimal PenaltyAmount,
    decimal Balance,
    DateTimeOffset CreatedAt);
