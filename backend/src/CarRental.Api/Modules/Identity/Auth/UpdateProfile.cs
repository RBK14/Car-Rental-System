using System.Security.Claims;

using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Identity.Users;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// The signed-in user corrects their first name, last name and phone number. The e-mail address stays as it is.
/// Any signed-in account may use it, like <c>GET /api/auth/me</c>.
/// </summary>
internal static class UpdateProfile
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/me", HandleAsync)
            .WithName("UpdateProfile")
            .RequireAuthorization()
            .WithValidation<UpdateProfileRequest>()
            .Produces<CurrentUserResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesErrors(Errors.Identity.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        UpdateProfileRequest request,
        ClaimsPrincipal principal,
        UserManager<ApplicationUser> userManager)
    {
        if (await userManager.GetUserAsync(principal) is not { } user)
        {
            // A valid cookie of an account that no longer exists is answered like no cookie, as in GET /me.
            return TypedResults.Unauthorized();
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();

        // UpdateAsync checks the concurrency stamp, so a parallel change of the account is a conflict, not lost.
        var updated = UserChanges.Checked(await userManager.UpdateAsync(user), "Updating the profile");
        if (updated.IsError)
        {
            return updated.Errors.ToProblem();
        }

        return TypedResults.Ok(CurrentUserResponse.From(user, [.. await userManager.GetRolesAsync(user)]));
    }
}
