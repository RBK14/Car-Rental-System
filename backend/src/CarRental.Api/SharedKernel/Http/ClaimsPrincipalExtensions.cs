using System.Globalization;
using System.Security.Claims;

namespace CarRental.Api.SharedKernel.Http;

/// <summary>
/// Helpers for reading the signed-in user from the request principal.
/// </summary>
internal static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Id of the signed-in user from the <see cref="ClaimTypes.NameIdentifier"/> claim.
    /// A missing or malformed claim is a bug once the request has passed authorization; it throws rather than
    /// attribute a change to nobody.
    /// </summary>
    public static long GetUserId(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        return long.TryParse(
            principal.FindFirstValue(ClaimTypes.NameIdentifier),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var id)
            ? id
            : throw new InvalidOperationException("The signed-in user has no valid user id claim.");
    }
}
