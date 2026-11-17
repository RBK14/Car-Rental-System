using ErrorOr;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// Public interface of the Fleet module for taking a car out of service. Reservations uses it (e.g. when a car comes
/// back damaged) instead of writing to fleet tables.
/// </summary>
internal interface ICarAvailabilityCommand
{
    /// <summary>
    /// Sets the status of the car to Unavailable with the reason and records the change in the status history.
    /// A car that is already unavailable for the same reason is left as it is.
    /// </summary>
    /// <param name="carId">Id of the car.</param>
    /// <param name="reason">Why the car is unavailable; required.</param>
    /// <param name="changedBy">Id of the user the change is attributed to.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>
    /// <c>Fleet.CarNotFound</c>, <c>Fleet.UnavailableReasonRequired</c>, <c>Fleet.UnavailableReasonTooLong</c> or
    /// <c>Fleet.ConcurrentModification</c> on failure.
    /// </returns>
    /// <remarks>
    /// Saves the request's <c>AppDbContext</c>, so changes the caller has pending in it are saved in the same database
    /// transaction. A caller that needs its own later changes to be atomic with this one calls it inside a transaction.
    /// </remarks>
    Task<ErrorOr<Success>> MakeUnavailableAsync(
        long carId,
        string reason,
        long changedBy,
        CancellationToken cancellationToken);
}
