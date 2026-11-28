using CarRental.Api.Modules.Identity.Domain;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Response of <c>GET /api/auth/me</c>, <c>PUT /api/auth/me</c> and of sign-in and registration: the signed-in user
/// and their roles.
/// </summary>
/// <param name="Id">User id.</param>
/// <param name="Email">E-mail address, also the user name; it cannot be changed.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="PhoneNumber">Phone number; always set for customers, optional for staff accounts.</param>
/// <param name="Roles">Roles of the account.</param>
internal sealed record CurrentUserResponse(
    long Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    IReadOnlyList<string> Roles)
{
    public static CurrentUserResponse From(ApplicationUser user, IReadOnlyList<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, user.PhoneNumber, roles);
}
