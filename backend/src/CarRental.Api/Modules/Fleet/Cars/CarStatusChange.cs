using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;

using ErrorOr;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Changes the stored status of a car and records the change in <c>car_status_history</c>, in one save.
/// </summary>
internal static class CarStatusChange
{
    private static readonly DatabaseErrorMap StatusErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Fleet.ConcurrentModification);

    /// <summary>
    /// Sets the status of the car. Asking for the status (and, for <see cref="CarStatus.Unavailable"/>, the reason)
    /// the car already has changes nothing, records nothing and succeeds.
    /// </summary>
    /// <param name="dbContext">Context the car is loaded into and saved from.</param>
    /// <param name="carId">Id of the car.</param>
    /// <param name="status">New status.</param>
    /// <param name="reason">
    /// Why the car is unavailable; must be given for <see cref="CarStatus.Unavailable"/>, ignored for the other statuses.
    /// </param>
    /// <param name="changedBy">Id of the user making the change.</param>
    /// <param name="changedAt">Time of the change.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public static async Task<ErrorOr<Success>> ApplyAsync(
        AppDbContext dbContext,
        long carId,
        CarStatus status,
        string? reason,
        long changedBy,
        DateTimeOffset changedAt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (await dbContext.Cars.FindAsync([carId], cancellationToken) is not { } car)
        {
            return Errors.Fleet.CarNotFound;
        }

        reason = status == CarStatus.Unavailable ? reason?.Trim() : null;
        if (car.Status == status && car.UnavailableReason == reason)
        {
            return Result.Success;
        }

        dbContext.CarStatusHistory.Add(car.ChangeStatus(status, reason, changedBy, changedAt));

        return await dbContext.TrySaveChangesAsync(StatusErrors, cancellationToken);
    }
}
