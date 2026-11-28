namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// Unavailable reasons with a meaning for the system. Other reasons are free text typed by staff.
/// </summary>
internal static class CarUnavailableReasons
{
    /// <summary>
    /// The car needs service: written when a return marks it so (RB-11) and counted as "in service" in the fleet
    /// summary.
    /// </summary>
    public const string Service = "Service";
}
