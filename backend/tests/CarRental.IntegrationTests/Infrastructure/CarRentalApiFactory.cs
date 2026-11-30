using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Testcontainers.PostgreSql;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the API in the Development environment against a throwaway PostgreSQL container.
/// The API applies migrations and seeds sample data on startup, as it does locally.
/// </summary>
public class CarRentalApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminPassword = "Test-Admin-123!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public string ConnectionString => _postgres.GetConnectionString();

    /// <summary>
    /// Throwaway directory for uploaded car photos, so tests do not write into the source tree.
    /// </summary>
    public string PhotoStoragePath { get; } = Path.Combine(Path.GetTempPath(), $"car-rental-tests-{Guid.NewGuid():N}");

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _postgres.DisposeAsync();

        if (Directory.Exists(PhotoStoragePath))
        {
            Directory.Delete(PhotoStoragePath, recursive: true);
        }
    }

    /// <summary>
    /// Whether the demo data (car photos and statuses, demo accounts, reservations) is seeded. Off here; the
    /// demo-data factory turns it on.
    /// </summary>
    protected virtual bool DemoData => false;

    /// <summary>
    /// Password of the demo accounts. <see langword="null"/> keeps the value from configuration.
    /// </summary>
    protected virtual string? DemoPassword => null;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting($"ConnectionStrings:{AppDbContext.ConnectionStringName}", ConnectionString);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:DemoData", DemoData ? "true" : "false");
        if (DemoPassword is { } demoPassword)
        {
            builder.UseSetting("Seed:DemoPassword", demoPassword);
        }

        builder.UseSetting("CarPhotos:StoragePath", PhotoStoragePath);
    }
}
