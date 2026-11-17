namespace CarRental.Api.Infrastructure.Security;

/// <summary>
/// Authorization policy names, used with <c>RequireAuthorization(AuthPolicy.Staff)</c> on endpoint groups.
/// </summary>
internal static class AuthPolicy
{
    /// <summary>
    /// Staff or Admin: an administrator can do everything a staff member can.
    /// </summary>
    public const string Staff = "Staff";

    /// <summary>
    /// Admin only.
    /// </summary>
    public const string Admin = "Admin";

    /// <summary>
    /// Customer only: staff and administrators are excluded (e.g. creating a reservation).
    /// </summary>
    public const string Customer = "Customer";
}
