using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;

using ErrorOr;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Shared helpers for multi-step account changes (role change and lock).
/// </summary>
internal static class UserChanges
{
    /// <summary>
    /// Runs <paramref name="attempt"/> in a transaction committed only on success, so an account is never left half
    /// changed (e.g. locked with sessions still valid). Like <see cref="AccountCreation"/>, every attempt runs inside the
    /// execution strategy from a clean change tracker and loads the user anew.
    /// </summary>
    public static Task<ErrorOr<Success>> InTransactionAsync(
        AppDbContext dbContext,
        Func<CancellationToken, Task<ErrorOr<Success>>> attempt,
        CancellationToken cancellationToken) =>
        dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            async attemptCancellationToken =>
            {
                dbContext.ChangeTracker.Clear();

                // Disposing the transaction without a commit rolls it back.
                await using var transaction = await dbContext.Database.BeginTransactionAsync(attemptCancellationToken);

                var result = await attempt(attemptCancellationToken);
                if (!result.IsError)
                {
                    await transaction.CommitAsync(attemptCancellationToken);
                }

                return result;
            },
            cancellationToken);

    /// <summary>
    /// Maps the result of a <see cref="UserManager{TUser}"/> update. Every update checks the account's
    /// <c>concurrency_stamp</c> (<c>UPDATE ... WHERE concurrency_stamp = @loaded</c>); when another request changed the
    /// account after it was loaded, Identity reports <c>ConcurrencyFailure</c>, which becomes
    /// <see cref="Errors.Identity.ConcurrentModification"/> and rolls the transaction back. Other failures are bugs.
    /// </summary>
    public static ErrorOr<Success> Checked(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return Result.Success;
        }

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            return Errors.Identity.ConcurrentModification;
        }

        var errors = string.Join(" ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
        throw new InvalidOperationException($"{operation} failed: {errors}");
    }
}
