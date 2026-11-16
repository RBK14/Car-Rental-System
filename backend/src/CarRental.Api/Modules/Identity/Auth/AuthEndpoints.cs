using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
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
            .ProducesErrors(Errors.Identity.InvalidCredentials, Errors.Identity.LockedOut, Errors.Identity.AccountLocked);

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
        var created = await AccountCreation.CreateAsync(
            dbContext,
            userManager,
            () => NewCustomer(request),
            request.Password,
            Roles.Customer,
            cancellationToken);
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
    /// <remarks>
    /// Identity checks the lockout before the password, so a locked account answers <c>LockedOut</c> or, when an
    /// administrator locked it, <c>AccountLocked</c> even for a wrong password, and such an attempt is not counted.
    /// This reveals that the account exists and is locked, which is accepted: the account cannot be used anyway.
    /// </remarks>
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
            return AccountLock.IsLockedByAdministrator(user) ? Errors.Identity.AccountLocked : Errors.Identity.LockedOut;
        }

        // Also covers IsNotAllowed and RequiresTwoFactor, which the current Identity options never produce.
        if (!result.Succeeded)
        {
            return Errors.Identity.InvalidCredentials;
        }

        return ToResponse(user, [.. await userManager.GetRolesAsync(user)]);
    }

    private static ApplicationUser NewCustomer(RegisterRequest request)
    {
        var email = request.Email.Trim();

        return new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
        };
    }

    private static CurrentUserResponse ToResponse(ApplicationUser user, IReadOnlyList<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, roles);
}
