using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Domain;

/// <summary>
/// Application user (table <c>identity.users</c>) holding both sign-in and personal data;
/// the phone number is <see cref="IdentityUser{TKey}.PhoneNumber"/>.
/// </summary>
internal sealed class ApplicationUser : IdentityUser<long>
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;
}
