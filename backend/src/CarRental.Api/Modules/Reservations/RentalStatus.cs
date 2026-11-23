namespace CarRental.Api.Modules.Reservations;

/// <summary>
/// Derived car status from active reservations. Stored fleet statuses (Available, Unavailable, Retired) stay in Fleet.
/// </summary>
internal enum RentalStatus
{
    /// <summary>
    /// The car has a pending or confirmed reservation that is in progress or starts today.
    /// </summary>
    Reserved,

    /// <summary>
    /// The car is issued and the planned return is still in the future.
    /// </summary>
    Rented,

    /// <summary>
    /// The return is late, or the car is issued past its planned end (blocking rental).
    /// </summary>
    LateReturn,
}
