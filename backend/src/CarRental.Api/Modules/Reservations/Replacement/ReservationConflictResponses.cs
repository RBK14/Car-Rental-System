using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Management;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// A pending or confirmed reservation whose car cannot be issued for it: the car is blocked by a late or overdue
/// rental, or staff set it Unavailable or Retired (RB-27).
/// </summary>
/// <param name="Kind">Why the reservation is in conflict.</param>
/// <param name="BlockingRental">The blocking rental; set only for <see cref="ReservationConflictKind.BlockingRental"/>.</param>
/// <param name="UnavailableReason">
/// Why the car is unavailable; set only for <see cref="ReservationConflictKind.CarUnavailable"/>, when a reason was given.
/// </param>
internal sealed record ReservationConflictItem(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    StaffReservationCustomer Customer,
    StaffReservationCarSummary Car,
    ReservationConflictKind Kind,
    BlockingRental? BlockingRental,
    string? UnavailableReason);

/// <summary>
/// Why a reservation is in conflict. A reservation that matches several kinds is reported once, as
/// <see cref="BlockingRental"/>.
/// </summary>
internal enum ReservationConflictKind
{
    /// <summary>The car has a late or overdue rental that ends before this reservation starts.</summary>
    BlockingRental,

    /// <summary>Staff set the car Unavailable.</summary>
    CarUnavailable,

    /// <summary>Staff retired the car.</summary>
    CarRetired,
}

/// <summary>
/// The active rental that blocks issue of the conflicting reservation.
/// </summary>
internal sealed record BlockingRental(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset EndAt);
