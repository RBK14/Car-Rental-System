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
}
