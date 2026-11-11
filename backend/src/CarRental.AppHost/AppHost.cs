var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.CarRental_Api>("api");

builder.Build().Run();
