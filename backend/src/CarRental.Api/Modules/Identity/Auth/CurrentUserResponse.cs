using CarRental.Api.Modules.Identity.Domain;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Response of <c>GET /api/auth/me</c> and of sign-in and registration: the signed-in user and their roles.
/// </summary>
internal sealed record CurrentUserResponse(
    long Id,
    string Email,
    string FirstName,
    string LastName,
    IReadOnlyList<string> Roles)
{
    public static CurrentUserResponse From(ApplicationUser user, IReadOnlyList<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, roles);
}
