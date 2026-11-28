namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Body of <c>PUT /api/auth/me</c>: the personal data the signed-in user may correct. The e-mail address is the user
/// name and cannot be changed, so it is not part of the request.
/// </summary>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="PhoneNumber">Phone number: optional leading '+', 9 to 15 digits, spaces and hyphens allowed.</param>
internal sealed record UpdateProfileRequest(string FirstName, string LastName, string PhoneNumber);
