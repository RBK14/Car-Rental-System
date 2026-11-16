namespace CarRental.Api.Modules.Identity.Domain;

/// <summary>
/// Authorization policy names, used with <c>RequireAuthorization(Policies.Staff)</c> on endpoint groups.
/// </summary>
internal static class Policies
{
    /// <summary>
    /// Staff or Admin: an administrator can do everything a staff member can.
    /// </summary>
    public const string Staff = "Staff";

    /// <summary>
    /// Admin only.
    /// </summary>
    public const string Admin = "Admin";
}
