using CarRental.Api.Infrastructure;
using CarRental.Api.Infrastructure.OpenApi;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();

var app = builder.Build();

app.UseExceptionHandler();

// Error status codes without a body (404 for unknown routes, 401/403 from authorization) get a ProblemDetails body.
app.UseStatusCodePages();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment() && !BuildTimeOpenApi.IsGenerating)
{
    app.MapApiDocumentation();
    await app.MigrateDatabaseAsync();
    await DatabaseSeeder.SeedAsync(app.Services);
}

app.MapDefaultEndpoints();

await app.RunAsync();

public partial class Program;
