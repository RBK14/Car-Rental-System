using CarRental.Api.Infrastructure.Persistence;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CarRental.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public class DatabaseMigrationTests(CarRentalApiFactory factory)
{
    public static TheoryData<string, string[]> SchemaTables => new()
    {
        { "identity", ["users", "roles", "user_roles", "user_claims", "user_logins", "user_tokens", "role_claims", "data_protection_keys"] },
        { "catalog", ["categories"] },
        { "fleet", ["makes", "models", "cars", "equipment", "car_equipment", "car_status_history"] },
        { "reservations", ["reservations", "reservation_history", "handover_protocols", "payments"] },
    };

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

    [Theory]
    [MemberData(nameof(SchemaTables))]
    public async Task Startup_CreatesModuleTablesInModuleSchema(string schema, string[] expectedTables)
    {
        _ = factory.Services;

        var tables = await GetTablesAsync(schema);

        Assert.Equivalent(expectedTables, tables, strict: true);
    }

    [Fact]
    public async Task Model_QueriesEntitiesWithNavigations()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cars = await dbContext.Cars
            .Include(c => c.Model).ThenInclude(m => m.Make)
            .Include(c => c.Equipment)
            .ToListAsync();
        var reservations = await dbContext.Reservations
            .Include(r => r.Payments)
            .Include(r => r.HandoverProtocols)
            .Include(r => r.History)
            .ToListAsync();

        Assert.NotNull(cars);
        Assert.NotNull(reservations);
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
