using CarRental.Api.Infrastructure.Persistence;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CarRental.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public class DatabaseMigrationTests(CarRentalApiFactory factory)
{
    private static readonly string[] IdentityTables =
    [
        "users", "roles", "user_roles", "user_claims", "user_logins", "user_tokens", "role_claims", "data_protection_keys",
    ];

    [Fact]
    public async Task Startup_AppliesAllMigrations()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var applied = await dbContext.Database.GetAppliedMigrationsAsync();
        var pending = await dbContext.Database.GetPendingMigrationsAsync();

        Assert.NotEmpty(applied);
        Assert.Empty(pending);
    }

    [Fact]
    public async Task Startup_CreatesIdentityTablesInIdentitySchema()
    {
        _ = factory.Services;

        var tables = await GetTablesAsync("identity");

        Assert.Equivalent(IdentityTables, tables, strict: true);
    }

    private async Task<List<string>> GetTablesAsync(string schema)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = @schema",
            connection);
        command.Parameters.AddWithValue("schema", schema);

        var tables = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }
}
