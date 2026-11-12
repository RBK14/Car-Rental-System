using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Infrastructure.Persistence;

internal static class DatabaseMigrator
{
    /// <summary>
    /// Applies pending EF Core migrations on startup. Intended for the Development environment only.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
