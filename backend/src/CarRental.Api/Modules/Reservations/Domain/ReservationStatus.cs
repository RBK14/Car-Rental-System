namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Reservation state machine states. Active ones (blocking the car's dates): <see cref="PendingPayment"/>,
/// <see cref="Confirmed"/>, <see cref="CarIssued"/>, <see cref="LateReturn"/>.
/// </summary>
internal enum ReservationStatus
{
    /// <summary>Awaiting payment.</summary>
    PendingPayment,

    /// <summary>Confirmed (paid).</summary>
    Confirmed,

    /// <summary>Car handed over to the customer.</summary>
    CarIssued,

    /// <summary>Car not returned by the end date.</summary>
    LateReturn,

    /// <summary>Rental completed.</summary>
    Completed,

    /// <summary>Cancelled.</summary>
    Cancelled,

    /// <summary>Car not picked up (no-show).</summary>
    NoShow,
}
