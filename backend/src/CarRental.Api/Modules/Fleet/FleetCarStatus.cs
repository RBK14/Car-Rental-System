using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// Status of a car as staff see it in the fleet list, the car details and the fleet summary: the stored status set by
/// hand (<see cref="CarStatus"/>) combined with the status derived from reservations (<see cref="RentalStatus"/>).
/// </summary>
internal enum FleetCarStatus
{
    /// <summary>Stored Available and no reservation in progress or starting today.</summary>
    Available,

    /// <summary>Stored Available with a pending or confirmed reservation in progress or starting today.</summary>
    Reserved,

    /// <summary>Issued to a customer, planned return in the future.</summary>
    Rented,

    /// <summary>Late return, or issued past its planned end (blocking rental, RB-27).</summary>
    LateReturn,

    /// <summary>Stored Unavailable (e.g. service) and not at a customer.</summary>
    Unavailable,

    /// <summary>Retired from the fleet.</summary>
    Retired,
}

/// <summary>
/// The one rule that combines the stored and the derived status, shared by the car list, the car details, the fleet
/// summary and the staff dashboard, so they cannot disagree.
/// </summary>
internal static class FleetCarStatuses
{
    /// <summary>
    /// Combines the stored status with the derived one. A retired car stays retired. A car at a customer
    /// (<see cref="RentalStatus.LateReturn"/>, <see cref="RentalStatus.Rented"/>) shows that, even when it was marked
    /// Unavailable meanwhile, because it is not in the yard. A reservation shows only on an Available car; an
    /// Unavailable car stays Unavailable, so staff see it needs attention before the pickup.
    /// </summary>
    /// <param name="stored">Status set by hand in Fleet.</param>
    /// <param name="rental">Status derived from reservations, or <see langword="null"/> when there is none.</param>
    public static FleetCarStatus Resolve(CarStatus stored, RentalStatus? rental) => (stored, rental) switch
    {
        (CarStatus.Retired, _) => FleetCarStatus.Retired,
        (_, RentalStatus.LateReturn) => FleetCarStatus.LateReturn,
        (_, RentalStatus.Rented) => FleetCarStatus.Rented,
        (CarStatus.Unavailable, _) => FleetCarStatus.Unavailable,
        (_, RentalStatus.Reserved) => FleetCarStatus.Reserved,
        _ => FleetCarStatus.Available,
    };
}
