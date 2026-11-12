using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fills an empty Development database: roles, the first administrator, categories and the sample fleet.
/// Each part is skipped when its data already exists, so the seeder can run on every startup.
/// </summary>
internal sealed partial class DatabaseSeeder(
    AppDbContext dbContext,
    RoleManager<IdentityRole<long>> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<SeedOptions> options,
    ILogger<DatabaseSeeder> logger)
{
    private const string Economy = "Ekonomiczna";
    private const string Compact = "Kompaktowa";
    private const string MidSize = "Średnia";
    private const string Suv = "SUV";
    private const string Premium = "Premium";

    public static readonly IReadOnlyList<CategorySeed> Categories =
    [
        new(Economy, 129.00m),
        new(Compact, 159.00m),
        new(MidSize, 199.00m),
        new(Suv, 249.00m),
        new(Premium, 349.00m),
    ];

    public static readonly IReadOnlyList<ModelSeed> Models =
    [
        new("Toyota", "Yaris"),
        new("Toyota", "Corolla"),
        new("Toyota", "RAV4"),
        new("Skoda", "Fabia"),
        new("Skoda", "Octavia"),
        new("Volkswagen", "Golf"),
        new("Volkswagen", "Passat"),
        new("Volkswagen", "Touran"),
        new("Kia", "Ceed"),
        new("Kia", "Sportage"),
        new("BMW", "Seria 3"),
        new("BMW", "X3"),
        new("Tesla", "Model 3"),
    ];

    public static readonly IReadOnlyList<string> EquipmentNames =
    [
        "Klimatyzacja",
        "Tempomat",
        "Apple CarPlay / Android Auto",
        "Nawigacja GPS",
        "Czujniki parkowania",
        "Kamera cofania",
        "Podgrzewane fotele",
        "Hak holowniczy",
    ];

    /// <summary>
    /// Equipment of every car in a category; higher categories include everything below.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> EquipmentByCategory = new Dictionary<string, string[]>
    {
        [Economy] = ["Klimatyzacja"],
        [Compact] = ["Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto"],
        [MidSize] = ["Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto", "Nawigacja GPS", "Czujniki parkowania"],
        [Suv] =
        [
            "Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto", "Nawigacja GPS", "Czujniki parkowania",
            "Kamera cofania", "Hak holowniczy",
        ],
        [Premium] =
        [
            "Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto", "Nawigacja GPS", "Czujniki parkowania",
            "Kamera cofania", "Podgrzewane fotele",
        ],
    };

    /// <summary>
    /// Every category with manual cars also has automatic ones, so a replacement car
    /// with the same transmission can be found.
    /// </summary>
    public static readonly IReadOnlyList<CarSeed> Cars =
    [
        new("WA 101AA", "Yaris", Economy, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 42_000),
        new("WA 102AA", "Yaris", Economy, Transmission.Automatic, Drivetrain.Fwd, FuelType.Hybrid, 5, 18_000),
        new("WA 103AA", "Fabia", Economy, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 61_000),
        new("WA 104AA", "Ceed", Compact, Transmission.Manual, Drivetrain.Fwd, FuelType.Diesel, 5, 73_000),
        new("WA 105AA", "Golf", Compact, Transmission.Automatic, Drivetrain.Fwd, FuelType.Petrol, 5, 35_000),
        new("WA 106AA", "Corolla", Compact, Transmission.Automatic, Drivetrain.Fwd, FuelType.Hybrid, 5, 22_000),
        new("WA 107AA", "Octavia", MidSize, Transmission.Manual, Drivetrain.Fwd, FuelType.Diesel, 5, 88_000),
        new("WA 108AA", "Octavia", MidSize, Transmission.Automatic, Drivetrain.Awd, FuelType.Diesel, 5, 54_000),
        new("WA 109AA", "Passat", MidSize, Transmission.Automatic, Drivetrain.Fwd, FuelType.Petrol, 5, 47_000),
        new("WA 110AA", "Touran", MidSize, Transmission.Manual, Drivetrain.Fwd, FuelType.Diesel, 7, 92_000),
        new("WA 111AA", "Sportage", Suv, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 39_000),
        new("WA 112AA", "RAV4", Suv, Transmission.Automatic, Drivetrain.Awd, FuelType.Hybrid, 5, 27_000),
        new("WA 113AA", "Sportage", Suv, Transmission.Automatic, Drivetrain.Awd, FuelType.Diesel, 5, 51_000),
        new("WA 114AA", "Seria 3", Premium, Transmission.Automatic, Drivetrain.Rwd, FuelType.Petrol, 5, 31_000),
        new("WA 115AA", "X3", Premium, Transmission.Automatic, Drivetrain.Awd, FuelType.Diesel, 5, 44_000),
        new("WA 116AA", "Model 3", Premium, Transmission.Automatic, Drivetrain.Rwd, FuelType.Electric, 5, 15_000),
    ];

    /// <summary>
    /// Seeds the database in its own scope. Intended for startup in the Development environment, after migrations.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();

        await seeder.SeedRolesAsync();
        await seeder.SeedAdministratorAsync();
        await seeder.SeedCategoriesAsync(cancellationToken);
        await seeder.SeedFleetAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole<long>(role)), $"Creating role {role}");
            }
        }
    }

    private async Task SeedAdministratorAsync()
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            LogAdministratorSkipped(logger);
            return;
        }

        if (await userManager.FindByEmailAsync(settings.AdminEmail) is not null)
        {
            return;
        }

        var administrator = new ApplicationUser
        {
            UserName = settings.AdminEmail,
            Email = settings.AdminEmail,
            EmailConfirmed = true,
            FirstName = "Administrator",
            LastName = "Systemu",
        };

        EnsureSucceeded(await userManager.CreateAsync(administrator, settings.AdminPassword), "Creating the administrator");
        EnsureSucceeded(await userManager.AddToRoleAsync(administrator, Roles.Admin), "Assigning the Admin role");
    }

    private async Task SeedCategoriesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.Categories.AddRange(Categories.Select(category => new Category(category.Name, category.DailyRate)));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedFleetAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Makes.AnyAsync(cancellationToken))
        {
            return;
        }

        var equipment = EquipmentNames.ToDictionary(name => name, name => new Equipment(name));
        var makes = Models
            .Select(model => model.Make)
            .Distinct()
            .ToDictionary(name => name, name => new Make(name));
        dbContext.Equipment.AddRange(equipment.Values);
        dbContext.Makes.AddRange(makes.Values);
        await dbContext.SaveChangesAsync(cancellationToken);

        var models = Models.ToDictionary(model => model.Name, model => new Model(makes[model.Make].Id, model.Name));
        dbContext.Models.AddRange(models.Values);
        await dbContext.SaveChangesAsync(cancellationToken);

        var categoryIds = await dbContext.Categories.ToDictionaryAsync(c => c.Name, c => c.Id, cancellationToken);
        foreach (var seed in Cars)
        {
            var car = new Car(
                seed.RegistrationNumber,
                models[seed.Model].Id,
                categoryIds[seed.Category],
                seed.Transmission,
                seed.Drivetrain,
                seed.FuelType,
                seed.Seats,
                seed.Mileage);
            car.ReplaceEquipment(EquipmentByCategory[seed.Category].Select(name => equipment[name]));
            dbContext.Cars.Add(car);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"{action} failed: {errors}");
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Seed:AdminPassword is not set, so no administrator account was created. "
            + "Set Parameters:admin-password in the AppHost user secrets.")]
    private static partial void LogAdministratorSkipped(ILogger logger);

    internal sealed record CategorySeed(string Name, decimal DailyRate);

    internal sealed record ModelSeed(string Make, string Name);

    internal sealed record CarSeed(
        string RegistrationNumber,
        string Model,
        string Category,
        Transmission Transmission,
        Drivetrain Drivetrain,
        FuelType FuelType,
        int Seats,
        int Mileage);
}
