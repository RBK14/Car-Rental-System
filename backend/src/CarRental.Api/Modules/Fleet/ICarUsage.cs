using ErrorOr;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// Public interface of the Fleet module for effects of a rental on a car: taking it out of service and recording
/// mileage after a return. Reservations uses it instead of writing to fleet tables.
/// </summary>
internal interface ICarUsage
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
    Task<ErrorOr<Success>> MarkUnavailableAsync(
        long carId,
        string reason,
        long changedBy,
        CancellationToken cancellationToken);

    /// <summary>
    /// Updates the car's mileage when the new reading is higher than the stored one. An equal or lower reading leaves
    /// the mileage unchanged and succeeds.
    /// </summary>
    /// <param name="carId">Id of the car.</param>
    /// <param name="mileage">Mileage in kilometres at return.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>
    /// <c>Fleet.CarNotFound</c>, <c>Fleet.InvalidMileage</c> or <c>Fleet.ConcurrentModification</c> on failure.
    /// </returns>
    /// <remarks>
    /// Saves the request's <c>AppDbContext</c>, so changes the caller has pending in it are saved in the same database
    /// transaction. A caller that needs its own later changes to be atomic with this one calls it inside a transaction.
    /// </remarks>
    Task<ErrorOr<Success>> RecordMileageAsync(
        long carId,
        int mileage,
        CancellationToken cancellationToken);
}
