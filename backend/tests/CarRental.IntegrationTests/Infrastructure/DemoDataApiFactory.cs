namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// The Development API with the demo data on (<c>Seed:DemoData</c>), in its own PostgreSQL container and photo directory,
/// so the demo scenarios are not mixed with the other tests' data.
/// </summary>
public sealed class DemoDataApiFactory : CarRentalApiFactory
{
    /// <summary>Password of every demo account in the tests.</summary>
    public const string Password = "Demo-Password-123!";

    protected override bool DemoData => true;

    protected override string? DemoPassword => Password;
}
