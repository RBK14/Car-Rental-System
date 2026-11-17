using System.Security.Claims;

using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// The signed-in user. A valid cookie of an account that no longer exists is answered like no cookie (401).
/// </summary>
internal static class GetCurrentUser
{
    public const string Name = "GetCurrentUser";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/me", HandleAsync)
            .WithName(Name)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Ok<CurrentUserResponse>, UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal principal,
        UserManager<ApplicationUser> userManager)
    {
        if (await userManager.GetUserAsync(principal) is not { } user)
        {
            // No body here: UseStatusCodePages writes the ProblemDetails.
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(CurrentUserResponse.From(user, [.. await userManager.GetRolesAsync(user)]));
    }
}
