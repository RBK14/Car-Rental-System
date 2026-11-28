using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Lifts the lock of an account: a lock by an administrator and a temporary lockout after failed sign-ins alike, and
/// clears the failed sign-in count. Unlocking an account that is not locked succeeds and changes nothing.
/// </summary>
internal static class UnlockUser
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/unlock", HandleAsync)
            .WithName("UnlockUser")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(
                Errors.Identity.UserNotFound,
                Errors.Identity.CannotModifyOwnAccount,
                Errors.Identity.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        var currentUserId = principal.GetUserId();
        var unlocked = await UserChanges.InTransactionAsync(
            dbContext,
            attemptCancellationToken => UnlockAttemptAsync(dbContext, userManager, id, currentUserId, attemptCancellationToken),
            cancellationToken);

        return unlocked.ToResult(_ => TypedResults.NoContent());
    }

    private static async Task<ErrorOr<Success>> UnlockAttemptAsync(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        long id,
        long currentUserId,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Users.FindAsync([id], cancellationToken) is not { } user)
        {
            return Errors.Identity.UserNotFound;
        }

        if (user.Id == currentUserId)
        {
            return Errors.Identity.CannotModifyOwnAccount;
        }

        // Nothing to lift: repeating the request must not change the account again (WN-10).
        if (user.LockoutEnd is null && user.AccessFailedCount == 0)
        {
            return Result.Success;
        }

        var unlockResult = UserChanges.Checked(
            await userManager.SetLockoutEndDateAsync(user, lockoutEnd: null),
            "Clearing the lockout end");
        if (unlockResult.IsError)
        {
            return unlockResult;
        }

        // The lock only stops sign-ins, so there are no sessions to end and the security stamp stays as it is.
        return UserChanges.Checked(await userManager.ResetAccessFailedCountAsync(user), "Resetting the failed sign-ins");
    }
}
