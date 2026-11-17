using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Accounts of all roles, optionally filtered by a search phrase (first name, last name or e-mail, case-insensitive)
/// and by role.
/// </summary>
internal static class ListUsers
{
    /// <summary>
    /// Sort fields of the user list. By default by last name, then first name; the id keeps the order stable.
    /// </summary>
    private static readonly SortMap<UserQueries.UserRow> UserSorts = new SortMap<UserQueries.UserRow>(user => user.Id)
        .Add("lastName", user => user.LastName)
        .Add("firstName", user => user.FirstName)
        .Add("email", user => user.Email)
        .Default("lastName,firstName");

    /// <summary>Sort fields of the user list, for <see cref="ListUsersQueryValidator"/>.</summary>
    public static ISortFields Sorts => UserSorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("ListUsers")
            .WithValidation<ListUsersQuery>();

    private static async Task<Ok<PagedResult<UserResponse>>> HandleAsync(
        [AsParameters] ListUsersQuery query,
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var users = dbContext.Users.AsNoTracking().MatchingSearch(query.Search);

        if (!string.IsNullOrEmpty(query.Role))
        {
            var role = query.Role;
            users = users.Where(user => dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id
                && dbContext.Roles.Any(existing => existing.Id == userRole.RoleId && existing.Name == role)));
        }

        var page = await UserQueries.ToRows(users, dbContext).ToPagedAsync(query, UserSorts, cancellationToken);
        var now = timeProvider.GetUtcNow();

        return TypedResults.Ok(page.Map(row => row.ToResponse(now)));
    }
}
