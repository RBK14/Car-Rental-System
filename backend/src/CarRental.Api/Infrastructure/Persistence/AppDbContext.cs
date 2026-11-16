using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Identity.Persistence;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Persistence;

using ErrorOr;

using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Infrastructure.Persistence;

/// <summary>
/// Single database context for all modules. Entity mappings live next to their modules
/// (<c>IEntityTypeConfiguration</c> classes) and are picked up from this assembly.
/// </summary>
internal sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<long>, long>(options), IDataProtectionKeyContext
{
    /// <summary>
    /// Connection string name; matches the database resource in the Aspire AppHost.
    /// </summary>
    public const string ConnectionStringName = "car-rental-db";

    private const string MigrationsHistoryTable = "__ef_migrations_history";

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Make> Makes => Set<Make>();

    public DbSet<Model> Models => Set<Model>();

    public DbSet<Equipment> Equipment => Set<Equipment>();

    public DbSet<Car> Cars => Set<Car>();

    public DbSet<CarStatusHistory> CarStatusHistory => Set<CarStatusHistory>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    /// <summary>
    /// Provider and naming setup shared by the runtime registration and the design-time factory.
    /// </summary>
    public static void Configure(DbContextOptionsBuilder options, string? connectionString)
    {
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable))
            .UseSnakeCaseNamingConvention();
    }

    /// <summary>
    /// Saves changes and returns the error from <paramref name="errors"/> for a mapped database failure
    /// (constraint violation, concurrency conflict). Unmapped failures are rethrown.
    /// </summary>
    /// <remarks>
    /// After a failure the change tracker still holds the rejected changes; the context should not be saved again
    /// in the same request.
    /// </remarks>
    public async Task<ErrorOr<Success>> TrySaveChangesAsync(DatabaseErrorMap errors, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(errors);

        try
        {
            await SaveChangesAsync(cancellationToken);

            return Result.Success;
        }
        catch (DbUpdateException exception) when (errors.Translate(exception) is { } error)
        {
            return error;
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureIdentity();
        builder.Entity<DataProtectionKey>().ToTable("data_protection_keys", IdentityModelConfiguration.Schema);
        builder.ConfigureReservationsModel();

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
