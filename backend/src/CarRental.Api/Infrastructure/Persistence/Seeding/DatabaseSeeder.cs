using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fills the database: roles, the first administrator, categories and the sample fleet; with
/// <see cref="SeedOptions.DemoData"/> also car photos, demo accounts and reservations. Whatever already exists is
/// left alone, so the seeder can run on every startup.
/// </summary>
internal sealed partial class DatabaseSeeder(
    AppDbContext dbContext,
    RoleManager<IdentityRole<long>> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<SeedOptions> options,
    CarPhotoSeeder photoSeeder,
    DemoAccountSeeder accountSeeder,
    DemoReservationSeeder reservationSeeder,
    ILogger<DatabaseSeeder> logger)
{
    /// <summary>
    /// Seeds the database in its own scope, after migrations: on startup in Development, from the <c>migrate</c>
    /// command elsewhere.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();

        await seeder.SeedRolesAsync();
        await seeder.SeedAdministratorAsync();
        await seeder.SeedCategoriesAsync(cancellationToken);
        await seeder.SeedFleetAsync(cancellationToken);

        await seeder.SeedDemoDataAsync(cancellationToken);
    }

    private async Task SeedDemoDataAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.DemoData)
        {
            return;
        }

        await photoSeeder.SeedAsync(cancellationToken);
        await accountSeeder.SeedAsync(cancellationToken);
        await reservationSeeder.SeedAsync(cancellationToken);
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
        var existing = await dbContext.Categories.Select(category => category.Name).ToListAsync(cancellationToken);
        var missing = FleetSeedData.Categories.Where(category => !existing.Contains(category.Name)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        dbContext.Categories.AddRange(missing.Select(category => new Category(category.Name, category.DailyRate)));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedFleetAsync(CancellationToken cancellationToken)
    {
        var equipment = await dbContext.Equipment.ToDictionaryAsync(e => e.Name, cancellationToken);
        foreach (var name in FleetSeedData.EquipmentNames.Where(name => !equipment.ContainsKey(name)))
        {
            equipment[name] = new Equipment(name);
            dbContext.Equipment.Add(equipment[name]);
        }

        var makes = await dbContext.Makes.ToDictionaryAsync(m => m.Name, cancellationToken);
        var missingMakes = FleetSeedData.Models.Select(model => model.Make).Distinct().Where(name => !makes.ContainsKey(name));
        foreach (var name in missingMakes)
        {
            makes[name] = new Make(name);
            dbContext.Makes.Add(makes[name]);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Models are unique per make, so existing ones are matched on both.
        var existingModels = (await dbContext.Models.Select(m => new { m.MakeId, m.Name }).ToListAsync(cancellationToken))
            .Select(m => (m.MakeId, m.Name))
            .ToHashSet();
        dbContext.Models.AddRange(FleetSeedData.Models
            .Where(model => !existingModels.Contains((makes[model.Make].Id, model.Name)))
            .Select(model => new Model(makes[model.Make].Id, model.Name)));
        await dbContext.SaveChangesAsync(cancellationToken);

        var modelIds = new Dictionary<string, long>();
        foreach (var seed in FleetSeedData.Models)
        {
            var makeId = makes[seed.Make].Id;
            modelIds[seed.Name] = await dbContext.Models
                .Where(model => model.MakeId == makeId && model.Name == seed.Name)
                .Select(model => model.Id)
                .SingleAsync(cancellationToken);
        }

        var existingCars = await dbContext.Cars.Select(car => car.RegistrationNumber).ToListAsync(cancellationToken);
        var categoryIds = await dbContext.Categories.ToDictionaryAsync(c => c.Name, c => c.Id, cancellationToken);
        foreach (var seed in FleetSeedData.Cars.Where(seed => !existingCars.Contains(seed.RegistrationNumber)))
        {
            var car = new Car(
                seed.RegistrationNumber,
                modelIds[seed.Model],
                categoryIds[seed.Category],
                seed.Transmission,
                seed.Drivetrain,
                seed.FuelType,
                seed.Seats,
                seed.Mileage);
            car.ReplaceEquipment(FleetSeedData.EquipmentByCategory[seed.Category].Select(name => equipment[name]));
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
            + "Set Parameters:admin-password in the AppHost user secrets (Seed__AdminPassword in a deployment).")]
    private static partial void LogAdministratorSkipped(ILogger logger);
}
