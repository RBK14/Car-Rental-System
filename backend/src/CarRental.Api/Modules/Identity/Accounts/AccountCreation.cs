using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Accounts;

/// <summary>
/// Creates an account with its role in one transaction; shared by customer sign-up and staff account creation.
/// </summary>
internal static class AccountCreation
{
    private const string EmailField = "email";

    private const string PasswordField = "password";

    /// <summary>
    /// A concurrent registration with the same e-mail passes the uniqueness check of <see cref="UserManager{TUser}"/>
    /// and is stopped by the unique index; both e-mail and user name hold the e-mail address.
    /// </summary>
    private static readonly DatabaseErrorMap RegistrationErrors = new DatabaseErrorMap()
        .OnConstraint("ix_users_normalized_email", Errors.Identity.EmailTaken)
        .OnConstraint("ix_users_normalized_user_name", Errors.Identity.EmailTaken);

    /// <summary>
    /// Creates the user and assigns <paramref name="role"/> in one transaction, so no account is left without a role.
    /// </summary>
    /// <param name="dbContext">Context whose change tracker is cleared at the start of every attempt.</param>
    /// <param name="userManager">Creates the user and assigns the role.</param>
    /// <param name="createUser">
    /// Factory of the new user. It is called once per attempt, because a failed attempt may leave an id and a
    /// concurrency stamp on the instance, which a retry must not reuse.
    /// </param>
    /// <param name="password">Initial password, checked against the Identity password policy.</param>
    /// <param name="role">Role to assign, one of <see cref="Roles.All"/>.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <remarks>
    /// The Aspire integration may enable a retrying execution strategy, which allows a user-initiated transaction only
    /// inside <see cref="IExecutionStrategy"/>; each attempt starts over from a clean change tracker.
    /// </remarks>
    public static Task<ErrorOr<ApplicationUser>> CreateAsync(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        Func<ApplicationUser> createUser,
        string password,
        string role,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(createUser);
        ArgumentNullException.ThrowIfNull(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);

        return dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            attemptCancellationToken => CreateAttemptAsync(dbContext, userManager, createUser, password, role, attemptCancellationToken),
            cancellationToken);
    }

    private static async Task<ErrorOr<ApplicationUser>> CreateAttemptAsync(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        Func<ApplicationUser> createUser,
        string password,
        string role,
        CancellationToken cancellationToken)
    {
        // A failed attempt may leave the user and its role tracked; a retry must not save them twice.
        dbContext.ChangeTracker.Clear();

        var user = createUser();

        // Disposing the transaction without a commit rolls it back.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                return ToCreationError(result);
            }
        }
        catch (DbUpdateException exception) when (RegistrationErrors.Translate(exception) is { } error)
        {
            return error;
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException($"Assigning the {role} role failed: {Describe(roleResult)}");
        }

        await transaction.CommitAsync(cancellationToken);

        return user;
    }

    /// <summary>
    /// Maps the <see cref="UserManager{TUser}"/> failures that a valid request can still hit to catalogue errors.
    /// The validator checks the same rules first, so the others are bugs and are thrown.
    /// </summary>
    private static Error ToCreationError(IdentityResult result)
    {
        var codes = result.Errors.Select(error => error.Code).ToList();

        if (codes.Exists(code => code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return Errors.Identity.EmailTaken;
        }

        // Identity allows fewer characters in user names than the e-mail validator does in addresses.
        if (codes.Exists(code => code is nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName)))
        {
            return AtField(Errors.Identity.InvalidEmail, EmailField);
        }

        // PasswordTooShort, PasswordRequiresDigit and the other password policy codes.
        if (codes.Exists(code => code.StartsWith("Password", StringComparison.Ordinal)))
        {
            return AtField(Errors.Identity.PasswordTooWeak, PasswordField);
        }

        throw new InvalidOperationException($"Creating the user failed: {Describe(result)}");
    }

    /// <summary>
    /// The same validation error listed under the request <paramref name="field"/>, as the validator would report it.
    /// </summary>
    private static Error AtField(Error error, string field) =>
        Error.Validation(
            error.Code,
            error.Description,
            new Dictionary<string, object> { [ErrorOrResultExtensions.FieldMetadataKey] = field });

    private static string Describe(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
}
