using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Cars;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Persistence;
using CarRental.Api.SharedKernel;

using ErrorOr;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// <see cref="ICarAvailabilityCommand"/> on top of <see cref="CarStatusChange"/>, the same status change the staff
/// endpoint makes.
/// </summary>
internal sealed class CarAvailabilityCommand(AppDbContext dbContext, TimeProvider timeProvider) : ICarAvailabilityCommand
{
    public async Task<ErrorOr<Success>> MakeUnavailableAsync(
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
}
