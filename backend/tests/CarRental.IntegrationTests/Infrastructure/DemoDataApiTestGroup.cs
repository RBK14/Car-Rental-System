namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Shares one demo-data API instance and its PostgreSQL container across the demo seeder tests.
/// </summary>
[CollectionDefinition(Name)]
public sealed class DemoDataApiTestGroup : ICollectionFixture<DemoDataApiFactory>
{
    public const string Name = "DemoData";
}
