using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Signs in with e-mail and password. An unknown e-mail and a wrong password give the same error, so the response
/// does not reveal which accounts exist; failed attempts count towards the lockout.
/// </summary>
/// <remarks>
/// Identity checks the lockout before the password, so a locked account answers <c>LockedOut</c> or, when an
/// administrator locked it, <c>AccountLocked</c> even for a wrong password, and such an attempt is not counted.
/// This reveals that the account exists and is locked, which is accepted: the account cannot be used anyway.
/// </remarks>
internal static class Login
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/login", HandleAsync)
            .WithName("Login")
            .AllowAnonymous()
            .WithValidation<LoginRequest>()
            .Produces<CurrentUserResponse>()
            .ProducesErrors(Errors.Identity.InvalidCredentials, Errors.Identity.LockedOut, Errors.Identity.AccountLocked);

    private static async Task<IResult> HandleAsync(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        var signedIn = await SignInAsync(request, userManager, signInManager);

        return signedIn.ToResult(response => TypedResults.Ok(response));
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

        return CurrentUserResponse.From(user, [.. await userManager.GetRolesAsync(user)]);
    }
}
