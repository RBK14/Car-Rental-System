using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Accounts;

/// <summary>
/// Checks a password against the Identity <see cref="PasswordOptions"/>, mirroring the rules of the Identity
/// <c>PasswordValidator</c>. The options are the single source of the policy (set in <c>AddIdentityAndAuthorization</c>),
/// so request validation and <c>UserManager</c> cannot drift apart.
/// </summary>
internal static class PasswordPolicy
{
    /// <summary>
    /// Returns <see langword="true"/> when the password satisfies every rule enabled in <paramref name="options"/>.
    /// Like Identity, letters and digits are ASCII only; any other character counts as non-alphanumeric.
    /// </summary>
    public static bool IsSatisfiedBy(string password, PasswordOptions options)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(options);

        return password.Length >= options.RequiredLength
            && (!options.RequireUppercase || password.Any(char.IsAsciiLetterUpper))
            && (!options.RequireLowercase || password.Any(char.IsAsciiLetterLower))
            && (!options.RequireDigit || password.Any(char.IsAsciiDigit))
            && (!options.RequireNonAlphanumeric || password.Any(character => !char.IsAsciiLetterOrDigit(character)))
            && password.Distinct().Count() >= options.RequiredUniqueChars;
    }
}
