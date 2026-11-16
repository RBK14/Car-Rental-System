using CarRental.Api.Infrastructure;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

// Error status codes without a body (404 for unknown routes, 401/403 from authorization) get a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.MigrateDatabaseAsync();
    await DatabaseSeeder.SeedAsync(app.Services);
}

app.MapDefaultEndpoints();

await app.RunAsync();

public partial class Program;
