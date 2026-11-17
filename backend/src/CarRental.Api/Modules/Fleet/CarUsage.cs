using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Persistence;
using CarRental.Api.SharedKernel;

using ErrorOr;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// <see cref="ICarUsage"/> on top of <see cref="CarStatusChange"/> and <see cref="Car.RecordMileage"/>.
/// </summary>
internal sealed class CarUsage(AppDbContext dbContext, TimeProvider timeProvider) : ICarUsage
{
    private static readonly DatabaseErrorMap MileageErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Fleet.ConcurrentModification);

    public async Task<ErrorOr<Success>> MarkUnavailableAsync(
        long carId,
        string reason,
        long changedBy,
        CancellationToken cancellationToken)
    {
        // The staff endpoint checks the same rules in its request validator; other modules call without one.
        if (string.IsNullOrWhiteSpace(reason))
        {
            return Errors.Fleet.UnavailableReasonRequired;
        }

        if (reason.Trim().Length > CarConfiguration.UnavailableReasonMaxLength)
        {
            return Errors.Fleet.UnavailableReasonTooLong;
        }

        return await CarStatusChange.ApplyAsync(
            dbContext,
            carId,
            CarStatus.Unavailable,
            reason,
            changedBy,
            timeProvider.GetUtcNow(),
            cancellationToken);
    }

    public async Task<ErrorOr<Success>> RecordMileageAsync(
        long carId,
        int mileage,
        CancellationToken cancellationToken)
    {
        if (mileage < 0)
        {
            return Errors.Fleet.InvalidMileage;
        }

        if (await dbContext.Cars.FindAsync([carId], cancellationToken) is not { } car)
        {
            return Errors.Fleet.CarNotFound;
        }

        if (!car.RecordMileage(mileage))
        {
            return Result.Success;
        }

        return await dbContext.TrySaveChangesAsync(MileageErrors, cancellationToken);
    }
}
