using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.DataProtection;

namespace CarRental.Api.Infrastructure;

internal static class DependencyInjection
{
    /// <summary>
    /// Registers infrastructure services. Extends <see cref="IHostApplicationBuilder"/> rather than
    /// <see cref="IServiceCollection"/> because the Aspire integration needs the builder (configuration, health checks, telemetry).
    /// </summary>
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddPersistence();

        return builder;
    }

    private static void AddPersistence(this IHostApplicationBuilder builder)
    {
        // The connection string is resolved when the context is created, not at registration,
        // so hosts (e.g. integration tests) can supply it through configuration late.
        builder.Services.AddDbContext<AppDbContext>((services, options) =>
            AppDbContext.Configure(
                options,
                services.GetRequiredService<IConfiguration>().GetConnectionString(AppDbContext.ConnectionStringName)));

        // Aspire adds health checks, retries and telemetry on top of the registration above.
        builder.EnrichNpgsqlDbContext<AppDbContext>();

        builder.Services.AddDataProtection()
            .SetApplicationName("CarRental")
            .PersistKeysToDbContext<AppDbContext>();
    }
}
