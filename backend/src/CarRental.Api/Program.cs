using CarRental.Api.Infrastructure;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.MigrateDatabaseAsync();
    await DatabaseSeeder.SeedAsync(app.Services);
}

app.MapDefaultEndpoints();

await app.RunAsync();

public partial class Program;
