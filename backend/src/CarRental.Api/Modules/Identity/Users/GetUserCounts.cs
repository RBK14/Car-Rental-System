using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Numbers for the user list: all accounts, staff, administrators and locked accounts.
/// </summary>
internal static class GetUserCounts
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/counts", HandleAsync)
            .WithName("GetUserCounts");

    private static async Task<Ok<UserCounts>> HandleAsync(
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var users = dbContext.Users.AsNoTracking();

        var all = await users.CountAsync(cancellationToken);
        var staff = await CountWithRoleAsync(dbContext, Roles.Staff, cancellationToken);
        var admins = await CountWithRoleAsync(dbContext, Roles.Admin, cancellationToken);

        // Mirrors UserManager.IsLockedOutAsync and isLocked of the user list.
        var locked = await users.CountAsync(user => user.LockoutEnabled && user.LockoutEnd > now, cancellationToken);

        return TypedResults.Ok(new UserCounts(all, staff, admins, locked));
    }

    private static Task<int> CountWithRoleAsync(AppDbContext dbContext, string role, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking().CountAsync(
            user => dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id
                && dbContext.Roles.Any(existing => existing.Id == userRole.RoleId && existing.Name == role)),
            cancellationToken);
}
