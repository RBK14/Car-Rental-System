using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Testcontainers.PostgreSql;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the API in the Development environment against a throwaway PostgreSQL container.
/// The API applies migrations and seeds sample data on startup, as it does locally.
/// </summary>
public sealed class CarRentalApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminPassword = "Test-Admin-123!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting($"ConnectionStrings:{AppDbContext.ConnectionStringName}", ConnectionString);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
    }
}
