using CarRental.Api.Infrastructure;
using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.OpenApi;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Infrastructure.Persistence.Seeding;
using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Fleet.Photos;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();

var app = builder.Build();

// `migrate`: applies pending migrations, runs the seeder and exits. Outside Development, deployments run it once
// (with a connection string allowed to change the schema) before starting the new version.
if (args is ["migrate"])
{
    await app.MigrateDatabaseAsync();
    await DatabaseSeeder.SeedAsync(app.Services);
    return;
}

// First, so everything after it sees the original scheme and client address from Caddy.
app.UseForwardedHeaders();

app.UseExceptionHandler();

// Error status codes without a body (404 for unknown routes, 401/403 from authorization) get a ProblemDetails body.
app.UseStatusCodePages();

// Car photos are public, so they are served before authentication runs.
app.UseCarPhotoFiles();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment() && !BuildTimeOpenApi.IsGenerating)
{
    app.MapApiDocumentation();
    await app.MigrateDatabaseAsync();
    await DatabaseSeeder.SeedAsync(app.Services);
}

app.MapApi();
app.MapDefaultEndpoints();

await app.RunAsync();

public partial class Program;
