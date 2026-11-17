using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Switches a staff member or administrator account between the Staff and Admin roles; other roles of the account
/// are kept. Asking for the role the account already has changes nothing and succeeds.
/// </summary>
internal static class ChangeUserRole
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:long}/role", HandleAsync)
            .WithName("ChangeUserRole")
            .WithValidation<ChangeUserRoleRequest>()
            .Produces<UserResponse>()
            .ProducesErrors(
                Errors.Identity.UserNotFound,
                Errors.Identity.CannotModifyOwnAccount,
                Errors.Identity.NotStaffAccount,
                Errors.Identity.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ChangeUserRoleRequest request,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var currentUserId = principal.GetUserId();
        var changed = await UserChanges.InTransactionAsync(
            dbContext,
            attemptCancellationToken => ChangeRoleAttemptAsync(
                dbContext, userManager, id, currentUserId, request.Role, attemptCancellationToken),
            cancellationToken);
        if (changed.IsError)
        {
            return changed.Errors.ToProblem();
        }

        var user = await UserQueries.FindAsync(dbContext, id, timeProvider.GetUtcNow(), cancellationToken);

        return user.ToResult(response => TypedResults.Ok(response));
    }

    private static async Task<ErrorOr<Success>> ChangeRoleAttemptAsync(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        long id,
        long currentUserId,
        string role,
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

        var roles = await userManager.GetRolesAsync(user);
        if (!roles.Any(StaffRoleRule.IsStaffRole))
        {
            return Errors.Identity.NotStaffAccount;
        }

        var replaced = roles.Where(existing => StaffRoleRule.IsStaffRole(existing) && existing != role).ToList();
        if (replaced.Count > 0
            && UserChanges.Checked(await userManager.RemoveFromRolesAsync(user, replaced), "Removing the previous role") is { IsError: true } removeFailed)
        {
            return removeFailed;
        }

        var added = !roles.Contains(role);
        if (added && UserChanges.Checked(await userManager.AddToRoleAsync(user, role), $"Assigning the {role} role") is { IsError: true } addFailed)
        {
            return addFailed;
        }

        // The role claims are in the session cookies; a new stamp makes the cookie validation end those sessions.
        if (replaced.Count == 0 && !added)
        {
            return Result.Success;
        }

        return UserChanges.Checked(await userManager.UpdateSecurityStampAsync(user), "Renewing the security stamp");
    }
}
