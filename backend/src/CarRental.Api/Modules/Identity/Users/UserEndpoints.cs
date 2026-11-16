using System.Globalization;
using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Account administration: browsing all accounts, creating staff and administrator accounts, changing their role and
/// locking accounts. Mapped into the admin route group, whose policy authorizes every endpoint here.
/// </summary>
/// <remarks>
/// Role changes and locks renew the security stamp of the account, so its existing sessions end within
/// <c>SecurityStampValidationInterval</c>. Administrators cannot change the role of or lock their own account,
/// so the last administrator cannot lock themselves out of the back office by mistake.
/// </remarks>
internal static class UserEndpoints
{
    private const string GetUserName = "GetUser";

    /// <summary>
    /// Sort fields of the user list. By default by last name, then first name; the id keeps the order stable.
    /// </summary>
    private static readonly SortMap<UserRow> UserSorts = new SortMap<UserRow>(user => user.Id)
        .Add("lastName", user => user.LastName)
        .Add("firstName", user => user.FirstName)
        .Add("email", user => user.Email)
        .Default("lastName,firstName");

    /// <summary>Sort fields of the user list, for <see cref="UserListQueryValidator"/>.</summary>
    public static ISortFields Sorts => UserSorts;

    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapGet("/", ListUsersAsync)
            .WithName("ListUsers")
            .WithValidation<UserListQuery>();

        group.MapGet("/{id:long}", GetUserAsync)
            .WithName(GetUserName)
            .Produces<UserResponse>()
            .ProducesErrors(Errors.Identity.UserNotFound);

        group.MapPost("/", CreateStaffUserAsync)
            .WithName("CreateStaffUser")
            .WithValidation<CreateStaffUserRequest>()
            .Produces<UserResponse>(StatusCodes.Status201Created)
            // InvalidEmail and PasswordTooWeak also come from UserManager, after the validator has passed.
            .ProducesErrors(Errors.Identity.EmailTaken, Errors.Identity.InvalidEmail, Errors.Identity.PasswordTooWeak);

        group.MapPut("/{id:long}/role", ChangeUserRoleAsync)
            .WithName("ChangeUserRole")
            .WithValidation<ChangeUserRoleRequest>()
            .Produces<UserResponse>()
            .ProducesErrors(
                Errors.Identity.UserNotFound,
                Errors.Identity.CannotModifyOwnAccount,
                Errors.Identity.NotStaffAccount,
                Errors.Identity.ConcurrentModification);

        group.MapPost("/{id:long}/lock", LockUserAsync)
            .WithName("LockUser")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(
                Errors.Identity.UserNotFound,
                Errors.Identity.CannotModifyOwnAccount,
                Errors.Identity.ConcurrentModification);

        return group;
    }

    /// <summary>
    /// Accounts of all roles, optionally filtered by a search phrase (first name, last name or e-mail, case-insensitive)
    /// and by role.
    /// </summary>
    private static async Task<Ok<PagedResult<UserResponse>>> ListUsersAsync(
        [AsParameters] UserListQuery query,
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

        var page = await ToRows(users, dbContext).ToPagedAsync(query, UserSorts, cancellationToken);
        var now = timeProvider.GetUtcNow();

        return TypedResults.Ok(page.Map(row => row.ToResponse(now)));
    }

    private static async Task<IResult> GetUserAsync(
        long id,
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(dbContext, id, timeProvider.GetUtcNow(), cancellationToken);

        return user.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>
    /// Creates a staff member or administrator account. Unlike customer sign-up, it does not sign anybody in.
    /// </summary>
    private static async Task<IResult> CreateStaffUserAsync(
        CreateStaffUserRequest request,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var created = await AccountCreation.CreateAsync(
            dbContext,
            userManager,
            () => NewStaffUser(request),
            request.Password,
            request.Role,
            cancellationToken);
        if (created.IsError)
        {
            return created.Errors.ToProblem();
        }

        var user = created.Value;

        return TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetUserName, new { id = user.Id }),
            new UserResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.FirstName,
                user.LastName,
                user.PhoneNumber,
                [request.Role],
                IsLocked: false));
    }

    /// <summary>
    /// Switches a staff member or administrator account between the Staff and Admin roles; other roles of the account
    /// are kept. Asking for the role the account already has changes nothing and succeeds.
    /// </summary>
    private static async Task<IResult> ChangeUserRoleAsync(
        long id,
        ChangeUserRoleRequest request,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var currentUserId = CurrentUserId(principal, userManager);
        var changed = await InTransactionAsync(
            dbContext,
            attemptCancellationToken => ChangeRoleAttemptAsync(
                dbContext, userManager, id, currentUserId, request.Role, attemptCancellationToken),
            cancellationToken);
        if (changed.IsError)
        {
            return changed.Errors.ToProblem();
        }

        var user = await FindUserAsync(dbContext, id, timeProvider.GetUtcNow(), cancellationToken);

        return user.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>
    /// Locks an account of any role indefinitely (see <see cref="AccountLock"/>) and ends its sessions. Locking a locked
    /// account succeeds and renews the lock.
    /// </summary>
    private static async Task<IResult> LockUserAsync(
        long id,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        var currentUserId = CurrentUserId(principal, userManager);
        var locked = await InTransactionAsync(
            dbContext,
            attemptCancellationToken => LockAttemptAsync(dbContext, userManager, id, currentUserId, attemptCancellationToken),
            cancellationToken);

        return locked.ToResult(_ => TypedResults.NoContent());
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
            && Checked(await userManager.RemoveFromRolesAsync(user, replaced), "Removing the previous role") is { IsError: true } removeFailed)
        {
            return removeFailed;
        }

        var added = !roles.Contains(role);
        if (added && Checked(await userManager.AddToRoleAsync(user, role), $"Assigning the {role} role") is { IsError: true } addFailed)
        {
            return addFailed;
        }

        // The role claims are in the session cookies; a new stamp makes the cookie validation end those sessions.
        if (replaced.Count == 0 && !added)
        {
            return Result.Success;
        }

        return Checked(await userManager.UpdateSecurityStampAsync(user), "Renewing the security stamp");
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
            && Checked(await userManager.SetLockoutEnabledAsync(user, enabled: true), "Enabling the lockout") is { IsError: true } enableFailed)
        {
            return enableFailed;
        }

        var lockResult = Checked(
            await userManager.SetLockoutEndDateAsync(user, AccountLock.LockedByAdministrator),
            "Setting the lockout end");
        if (lockResult.IsError)
        {
            return lockResult;
        }

        // The lockout stops new sign-ins only; a new stamp makes the cookie validation end the existing sessions.
        return Checked(await userManager.UpdateSecurityStampAsync(user), "Renewing the security stamp");
    }

    /// <summary>
    /// Runs <paramref name="attempt"/> in a transaction committed only on success, so an account is never left half
    /// changed (e.g. locked with sessions still valid). Like <see cref="AccountCreation"/>, every attempt runs inside the
    /// execution strategy from a clean change tracker and loads the user anew.
    /// </summary>
    private static Task<ErrorOr<Success>> InTransactionAsync(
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

    private static async Task<ErrorOr<UserResponse>> FindUserAsync(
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
    private static IQueryable<UserRow> ToRows(IQueryable<ApplicationUser> users, AppDbContext dbContext) =>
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
    /// Id of the signed-in administrator. The admin policy admits authenticated users only, so a missing or malformed
    /// id claim is a bug; it throws rather than skip the check that protects the administrator's own account.
    /// </summary>
    private static long CurrentUserId(ClaimsPrincipal principal, UserManager<ApplicationUser> userManager) =>
        long.TryParse(userManager.GetUserId(principal), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : throw new InvalidOperationException("The signed-in user has no valid user id claim.");

    private static ApplicationUser NewStaffUser(CreateStaffUserRequest request)
    {
        var email = request.Email.Trim();

        return new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
        };
    }

    /// <summary>
    /// Maps the result of a <see cref="UserManager{TUser}"/> update. Every update checks the account's
    /// <c>concurrency_stamp</c> (<c>UPDATE ... WHERE concurrency_stamp = @loaded</c>); when another request changed the
    /// account after it was loaded, Identity reports <c>ConcurrencyFailure</c>, which becomes
    /// <see cref="Errors.Identity.ConcurrentModification"/> and rolls the transaction back. Other failures are bugs.
    /// </summary>
    private static ErrorOr<Success> Checked(IdentityResult result, string operation)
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

    /// <summary>
    /// Database projection of a user. A class with settable properties rather than <see cref="UserResponse"/>, so EF
    /// Core can translate sorting by its properties; <see cref="UserResponse.IsLocked"/> is computed after the query.
    /// </summary>
    private sealed class UserRow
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
