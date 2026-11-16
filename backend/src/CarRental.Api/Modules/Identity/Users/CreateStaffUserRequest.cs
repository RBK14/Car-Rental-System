namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Body of <c>POST /api/admin/users</c>: data of the new staff member or administrator account.
/// </summary>
/// <param name="Email">E-mail address, also the user name.</param>
/// <param name="Password">Initial password, subject to the password policy.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="PhoneNumber">Optional phone number.</param>
/// <param name="Role"><c>Staff</c> or <c>Admin</c>.</param>
internal sealed record CreateStaffUserRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string Role);
