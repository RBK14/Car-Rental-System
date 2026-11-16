using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Customer sign-up, sign-in and sign-out with the Identity session cookie, and the signed-in user.
/// The cookie is always persistent; its lifetime and flags are set in <c>AddIdentityAndAuthorization</c>.
/// </summary>
internal static class AuthEndpoints
{
    private const string GetCurrentUserName = "GetCurrentUser";

    private const string EmailField = "email";

    private const string PasswordField = "password";

    /// <summary>
    /// A concurrent registration with the same e-mail passes the uniqueness check of <see cref="UserManager{TUser}"/>
    /// and is stopped by the unique index; both e-mail and user name hold the e-mail address.
    /// </summary>
    private static readonly DatabaseErrorMap RegistrationErrors = new DatabaseErrorMap()
        .OnConstraint("ix_users_normalized_email", Errors.Identity.EmailTaken)
        .OnConstraint("ix_users_normalized_user_name", Errors.Identity.EmailTaken);

    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapPost("/register", RegisterAsync)
            .WithName("Register")
            .AllowAnonymous()
            .WithValidation<RegisterRequest>()
            .Produces<CurrentUserResponse>(StatusCodes.Status201Created)
            // InvalidEmail and PasswordTooWeak also come from UserManager, after the validator has passed.
            .ProducesErrors(Errors.Identity.EmailTaken, Errors.Identity.InvalidEmail, Errors.Identity.PasswordTooWeak);

        group.MapPost("/login", LoginAsync)
            .WithName("Login")
            .AllowAnonymous()
            .WithValidation<LoginRequest>()
            .Produces<CurrentUserResponse>()
            .ProducesErrors(Errors.Identity.InvalidCredentials, Errors.Identity.LockedOut);

        group.MapPost("/logout", LogoutAsync)
            .WithName("Logout")
            .AllowAnonymous();

        group.MapGet("/me", GetCurrentUserAsync)
            .WithName(GetCurrentUserName)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return group;
    }

    /// <summary>
    /// Creates a customer account and signs it in, so the client does not have to log in right after signing up.
    /// </summary>
    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var created = await CreateCustomerAsync(request, dbContext, userManager, cancellationToken);
        if (created.IsError)
        {
            return created.Errors.ToProblem();
        }

        var user = created.Value;
        await signInManager.SignInAsync(user, isPersistent: true);

        return TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetCurrentUserName),
            ToResponse(user, [Roles.Customer]));
    }

    /// <summary>
    /// Signs in with e-mail and password. An unknown e-mail and a wrong password give the same error, so the response
    /// does not reveal which accounts exist; failed attempts count towards the lockout.
    /// </summary>
    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        var signedIn = await SignInAsync(request, userManager, signInManager);

        return signedIn.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>
    /// Ends the session by expiring the cookie. Anonymous, so a client with an expired session can still clear it.
    /// </summary>
    private static async Task<NoContent> LogoutAsync(SignInManager<ApplicationUser> signInManager)
    {
        await signInManager.SignOutAsync();

        return TypedResults.NoContent();
    }

    /// <summary>
    /// The signed-in user. A valid cookie of an account that no longer exists is answered like no cookie (401).
    /// </summary>
    private static async Task<Results<Ok<CurrentUserResponse>, UnauthorizedHttpResult>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        UserManager<ApplicationUser> userManager)
    {
        if (await userManager.GetUserAsync(principal) is not { } user)
        {
            // No body here: UseStatusCodePages writes the ProblemDetails.
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(ToResponse(user, [.. await userManager.GetRolesAsync(user)]));
    }

    /// <summary>
    /// Creates the user and assigns the Customer role in one transaction, so no account is left without a role.
    /// </summary>
    /// <remarks>
    /// The Aspire integration may enable a retrying execution strategy, which allows a user-initiated transaction only
    /// inside <see cref="IExecutionStrategy"/>; each attempt starts over from a clean change tracker.
    /// </remarks>
    private static Task<ErrorOr<ApplicationUser>> CreateCustomerAsync(
        RegisterRequest request,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        CancellationToken cancellationToken) =>
        dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            attemptCancellationToken => CreateCustomerAttemptAsync(request, dbContext, userManager, attemptCancellationToken),
            cancellationToken);

    private static async Task<ErrorOr<ApplicationUser>> CreateCustomerAttemptAsync(
        RegisterRequest request,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        // A failed attempt may leave the user and its role tracked; a retry must not save them twice.
        dbContext.ChangeTracker.Clear();

        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
        };

        // Disposing the transaction without a commit rolls it back.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var result = await userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                return ToRegistrationError(result);
            }
        }
        catch (DbUpdateException exception) when (RegistrationErrors.Translate(exception) is { } error)
        {
            return error;
        }

        var roleResult = await userManager.AddToRoleAsync(user, Roles.Customer);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException($"Assigning the {Roles.Customer} role failed: {Describe(roleResult)}");
        }

        await transaction.CommitAsync(cancellationToken);

        return user;
    }

    private static async Task<ErrorOr<CurrentUserResponse>> SignInAsync(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        if (await userManager.FindByEmailAsync(request.Email.Trim()) is not { } user)
        {
            return Errors.Identity.InvalidCredentials;
        }

        var result = await signInManager.PasswordSignInAsync(user, request.Password, isPersistent: true, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            return Errors.Identity.LockedOut;
        }

        // Also covers IsNotAllowed and RequiresTwoFactor, which the current Identity options never produce.
        if (!result.Succeeded)
        {
            return Errors.Identity.InvalidCredentials;
        }

        return ToResponse(user, [.. await userManager.GetRolesAsync(user)]);
    }

    /// <summary>
    /// Maps the <see cref="UserManager{TUser}"/> failures that a valid request can still hit to catalogue errors.
    /// The validator checks the same rules first, so the others are bugs and are thrown.
    /// </summary>
    private static Error ToRegistrationError(IdentityResult result)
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

    private static CurrentUserResponse ToResponse(ApplicationUser user, IReadOnlyList<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, roles);
}
