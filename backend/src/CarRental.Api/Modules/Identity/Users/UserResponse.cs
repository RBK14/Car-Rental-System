namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// An account as administrators see it, in the user list and the user details.
/// </summary>
/// <param name="Id">User id.</param>
/// <param name="Email">E-mail address, also the user name.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="PhoneNumber">Phone number; optional for staff and administrator accounts.</param>
/// <param name="Roles">Roles of the account, in alphabetical order.</param>
/// <param name="IsLocked">
/// The account cannot sign in now: locked by an administrator, or temporarily locked out after failed sign-ins.
/// </param>
internal sealed record UserResponse(
    long Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    IReadOnlyList<string> Roles,
    bool IsLocked);
