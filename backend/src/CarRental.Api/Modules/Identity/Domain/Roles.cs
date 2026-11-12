namespace CarRental.Api.Modules.Identity.Domain;

/// <summary>
/// Application roles. The Staff policy also accepts Admin.
/// </summary>
internal static class Roles
{
    public const string Customer = "Customer";

    public const string Staff = "Staff";

    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All = [Customer, Staff, Admin];
}
