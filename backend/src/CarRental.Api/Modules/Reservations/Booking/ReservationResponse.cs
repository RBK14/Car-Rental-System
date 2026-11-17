using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Reservation as returned after creation (and later by customer GET endpoints in CRS-105).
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
    DateTimeOffset CreatedAt);
