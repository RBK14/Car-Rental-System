using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Management;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// A pending or confirmed reservation whose car is blocked by a late or overdue rental (RB-27).
/// </summary>
internal sealed record ReservationConflictItem(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    StaffReservationCustomer Customer,
    StaffReservationCarSummary Car,
    BlockingRental BlockingRental);

/// <summary>
/// The active rental that blocks issue of the conflicting reservation.
/// </summary>
internal sealed record BlockingRental(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset EndAt);
