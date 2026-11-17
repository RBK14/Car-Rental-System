using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Locks an account of any role indefinitely (see <see cref="AccountLock"/>) and ends its sessions. Locking a locked
/// account succeeds and renews the lock.
/// </summary>
internal static class LockUser
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/lock", HandleAsync)
            .WithName("LockUser")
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
        var locked = await UserChanges.InTransactionAsync(
            dbContext,
            attemptCancellationToken => LockAttemptAsync(dbContext, userManager, id, currentUserId, attemptCancellationToken),
            cancellationToken);

        return locked.ToResult(_ => TypedResults.NoContent());
    }

    private static async Task<ErrorOr<Success>> LockAttemptAsync(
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

        // Identity ignores the lockout end while lockout is disabled for the account.
        if (!user.LockoutEnabled
            && UserChanges.Checked(await userManager.SetLockoutEnabledAsync(user, enabled: true), "Enabling the lockout") is { IsError: true } enableFailed)
        {
            return enableFailed;
        }

        var lockResult = UserChanges.Checked(
            await userManager.SetLockoutEndDateAsync(user, AccountLock.LockedByAdministrator),
            "Setting the lockout end");
        if (lockResult.IsError)
        {
            return lockResult;
        }

        // The lockout stops new sign-ins only; a new stamp makes the cookie validation end the existing sessions.
        return UserChanges.Checked(await userManager.UpdateSecurityStampAsync(user), "Renewing the security stamp");
    }
}
