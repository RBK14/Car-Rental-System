namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Shares one API instance and one PostgreSQL container across all integration tests.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<CarRentalApiFactory>
{
    public const string Name = "Api";
}
