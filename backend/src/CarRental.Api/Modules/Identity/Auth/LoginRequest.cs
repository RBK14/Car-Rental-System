namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Body of <c>POST /api/auth/login</c>: credentials of an existing account.
/// </summary>
internal sealed record LoginRequest(string Email, string Password);
