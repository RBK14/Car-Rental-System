var builder = DistributedApplication.CreateBuilder(args);

var postgresPassword = builder.AddParameter("postgres-password", secret: true);

var postgres = builder.AddPostgres("postgres", password: postgresPassword)
    .WithDataVolume("car-rental-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin(pgAdmin => pgAdmin.WithLifetime(ContainerLifetime.Persistent));

var database = postgres.AddDatabase("car-rental-db");

// Password of the first administrator, created by the Development data seeder.
var adminPassword = builder.AddParameter("admin-password", secret: true);

builder.AddProject<Projects.CarRental_Api>("api")
    .WithReference(database)
    .WithEnvironment("Seed__AdminPassword", adminPassword)
    .WithUrlForEndpoint("https", _ => new ResourceUrlAnnotation { Url = "/scalar", DisplayText = "Scalar (API reference)" })
    .WaitFor(database);

builder.Build().Run();
