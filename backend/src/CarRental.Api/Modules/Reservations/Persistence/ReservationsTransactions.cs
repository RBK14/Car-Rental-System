using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations.Domain;

using ErrorOr;

namespace CarRental.Api.Modules.Reservations.Persistence;

/// <summary>
/// Runs reservation write operations in a transaction that commits only on success. Every attempt starts from a
/// clean change tracker so the execution strategy can retry safely.
/// </summary>
internal static class ReservationsTransactions
{
    public static Task<ErrorOr<Reservation>> InTransactionAsync(
        AppDbContext dbContext,
        Func<CancellationToken, Task<ErrorOr<Reservation>>> attempt,
        CancellationToken cancellationToken) =>
        dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            attempt,
            async (_, state, attemptCancellationToken) =>
            {
                dbContext.ChangeTracker.Clear();

                await using var transaction = await dbContext.Database.BeginTransactionAsync(attemptCancellationToken);

                var result = await state(attemptCancellationToken);
                if (!result.IsError)
                {
                    await transaction.CommitAsync(attemptCancellationToken);
                }

                return result;
            },
            verifySucceeded: null,
            cancellationToken);
}
