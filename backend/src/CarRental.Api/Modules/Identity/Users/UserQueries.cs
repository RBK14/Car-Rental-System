using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Shared reads for the user endpoints.
/// </summary>
internal static class UserQueries
{
    public static async Task<ErrorOr<UserResponse>> FindAsync(
        AppDbContext dbContext,
        long id,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var row = await ToRows(dbContext.Users.AsNoTracking().Where(user => user.Id == id), dbContext)
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? Errors.Identity.UserNotFound : row.ToResponse(now);
    }

    /// <summary>
    /// Projects users to the columns of the response, with the role names from a correlated subquery, so the query
    /// neither loads password hashes and security stamps nor needs a query per user for the roles.
    /// </summary>
    public static IQueryable<UserRow> ToRows(IQueryable<ApplicationUser> users, AppDbContext dbContext) =>
        users.Select(user => new UserRow
        {
            Id = user.Id,
            Email = user.Email!,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            Roles = dbContext.Roles
                .Where(role => dbContext.UserRoles.Any(userRole => userRole.UserId == user.Id && userRole.RoleId == role.Id))
                .Select(role => role.Name!)
                .OrderBy(name => name)
                .ToList(),
            LockoutEnabled = user.LockoutEnabled,
            LockoutEnd = user.LockoutEnd,
        });

    /// <summary>
    /// Database projection of a user. A class with settable properties rather than <see cref="UserResponse"/>, so EF
    /// Core can translate sorting by its properties; <see cref="UserResponse.IsLocked"/> is computed after the query.
    /// </summary>
    internal sealed class UserRow
    {
        public long Id { get; init; }

        public string? Email { get; init; }

        public string FirstName { get; init; } = string.Empty;

        public string LastName { get; init; } = string.Empty;

        public string? PhoneNumber { get; init; }

        public List<string> Roles { get; init; } = [];

        public bool LockoutEnabled { get; init; }

        public DateTimeOffset? LockoutEnd { get; init; }

        /// <summary>Mirrors <c>UserManager.IsLockedOutAsync</c>: lockout enabled and its end in the future.</summary>
        public UserResponse ToResponse(DateTimeOffset now) =>
            new(Id, Email ?? string.Empty, FirstName, LastName, PhoneNumber, Roles, LockoutEnabled && LockoutEnd > now);
    }
}
