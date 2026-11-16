namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Body of <c>POST /api/auth/register</c>: data of the new customer account.
/// </summary>
internal sealed record RegisterRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string PhoneNumber);
