namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Settings of the Development data seeder (configuration section <c>Seed</c>).
/// </summary>
internal sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string AdminEmail { get; init; } = "admin@carrental.local";

    /// <summary>
    /// Comes from the AppHost user secrets (<c>Parameters:admin-password</c>); without it no administrator is created.
    /// </summary>
    public string? AdminPassword { get; init; }

    /// <summary>
    /// Adds demo data on top of the base data: car photos and statuses, demo accounts and reservations.
    /// </summary>
    public bool DemoData { get; init; }

    /// <summary>
    /// Password of every demo account; without it the demo accounts and reservations are skipped.
    /// </summary>
    public string? DemoPassword { get; init; }
}
