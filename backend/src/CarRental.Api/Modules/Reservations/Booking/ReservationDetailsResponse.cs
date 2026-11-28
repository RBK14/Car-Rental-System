using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// One of the customer's reservations with the car assigned to it and the history of operations. It has every field
/// of <see cref="ReservationResponse"/>, so a client reading that type can read this one too.
/// </summary>
/// <param name="Id">Reservation id.</param>
/// <param name="Number">Reservation number.</param>
/// <param name="Status">Current status.</param>
/// <param name="CarId">Id of the assigned car; it may differ from the chosen one after a replacement (RB-28).</param>
/// <param name="CategoryId">Guaranteed category.</param>
/// <param name="Transmission">Guaranteed transmission.</param>
/// <param name="StartAt">Start of the rental.</param>
/// <param name="EndAt">End of the rental.</param>
/// <param name="DailyRate">Daily rate stored in the reservation, in PLN.</param>
/// <param name="Days">Number of started 24-hour periods charged.</param>
/// <param name="TotalPrice">Price of the rental, in PLN.</param>
/// <param name="PenaltyAmount">Penalties added by staff, in PLN.</param>
/// <param name="Balance">Amount still to pay, in PLN.</param>
/// <param name="CreatedAt">When the reservation was made.</param>
/// <param name="Car">The assigned car.</param>
/// <param name="History">Operations on the reservation, oldest first.</param>
internal sealed record ReservationDetailsResponse(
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
    DateTimeOffset CreatedAt,
    ReservationCarResponse Car,
    IReadOnlyList<ReservationHistoryItem> History)
{
    public static ReservationDetailsResponse From(
        ReservationResponse reservation,
        ReservationCarResponse car,
        IReadOnlyList<ReservationHistoryItem> history) => new(
        reservation.Id,
        reservation.Number,
        reservation.Status,
        reservation.CarId,
        reservation.CategoryId,
        reservation.Transmission,
        reservation.StartAt,
        reservation.EndAt,
        reservation.DailyRate,
        reservation.Days,
        reservation.TotalPrice,
        reservation.PenaltyAmount,
        reservation.Balance,
        reservation.CreatedAt,
        car,
        history);
}

/// <summary>
/// The car assigned to a reservation, as the customer sees it. Registration number and mileage are staff data.
/// </summary>
/// <param name="Id">Car id.</param>
/// <param name="Make">Name of the make.</param>
/// <param name="Model">Name of the model.</param>
/// <param name="CategoryId">Id of the category.</param>
/// <param name="Category">Name of the category.</param>
/// <param name="Transmission">Transmission.</param>
/// <param name="PhotoUrl">URL of the car photo, relative to the site root; <see langword="null"/> when the car has none.</param>
internal sealed record ReservationCarResponse(
    long Id,
    string Make,
    string Model,
    long CategoryId,
    string Category,
    Transmission Transmission,
    string? PhotoUrl)
{
    public static ReservationCarResponse From(CatalogCar car) => new(
        car.Id,
        car.Make,
        car.Model,
        car.CategoryId,
        car.Category,
        car.Transmission,
        car.PhotoUrl);
}

/// <summary>
/// An operation on a reservation, as the customer sees it. Who made it (a staff member's id), staff notes and the ids
/// of replaced cars are internal and not shown.
/// </summary>
/// <param name="Event">What happened.</param>
/// <param name="FromStatus">Status before the operation, when it changed the status.</param>
/// <param name="ToStatus">Status after the operation, when it changed the status.</param>
/// <param name="ChangedAt">When it happened.</param>
/// <param name="OldEndAt">End of the rental before a term extension.</param>
/// <param name="NewEndAt">End of the rental after a term extension.</param>
/// <param name="PenaltyAmount">Penalty added with a term extension, in PLN.</param>
/// <param name="PenaltyReason">Reason of the penalty.</param>
internal sealed record ReservationHistoryItem(
    ReservationEvent Event,
    ReservationStatus? FromStatus,
    ReservationStatus? ToStatus,
    DateTimeOffset ChangedAt,
    DateTimeOffset? OldEndAt,
    DateTimeOffset? NewEndAt,
    decimal? PenaltyAmount,
    string? PenaltyReason);
