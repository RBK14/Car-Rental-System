using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CarRental.Api.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> so that creating migrations does not need the Aspire-provided connection string.
/// </summary>
internal sealed class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        AppDbContext.Configure(options, "Host=localhost;Database=car_rental_design_time");

        return new AppDbContext(options.Options);
    }
}
