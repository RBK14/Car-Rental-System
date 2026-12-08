using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Infrastructure.Persistence;

internal static class DatabaseMigrator
{
    /// <summary>
    /// Applies pending EF Core migrations. Runs on startup in Development and from the <c>migrate</c> command elsewhere.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
