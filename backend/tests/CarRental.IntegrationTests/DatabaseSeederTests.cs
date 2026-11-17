using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Infrastructure.Persistence.Seeding;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CarRental.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public class DatabaseSeederTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Startup_SeedsRoles()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<long>>>();

        var roles = await roleManager.Roles.Select(r => r.Name).ToListAsync();

        Assert.Equivalent(Roles.All, roles, strict: true);
    }

    [Fact]
    public async Task Startup_SeedsAdministratorWithPasswordFromConfiguration()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value.AdminEmail;

        var administrator = await userManager.FindByEmailAsync(adminEmail);

        Assert.NotNull(administrator);
        Assert.True(await userManager.IsInRoleAsync(administrator, Roles.Admin));
        Assert.True(await userManager.CheckPasswordAsync(administrator, CarRentalApiFactory.AdminPassword));
    }

    [Fact]
    public async Task Startup_SeedsCategoriesAndVariedFleet()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var categoryCount = await SeededCategories(dbContext).CountAsync();
        var cars = await SeededCars(dbContext).Include(c => c.Equipment).ToListAsync();

        Assert.Equal(DatabaseSeeder.Categories.Count, categoryCount);
        Assert.Equal(DatabaseSeeder.Cars.Count, cars.Count);
        Assert.Equal(2, cars.Select(c => c.Transmission).Distinct().Count());
        Assert.Equal(3, cars.Select(c => c.Drivetrain).Distinct().Count());
        Assert.Equal(4, cars.Select(c => c.FuelType).Distinct().Count());
        Assert.All(cars, car => Assert.NotEmpty(car.Equipment));
    }

    [Fact]
    public async Task Seed_RunTwice_DoesNotDuplicateData()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var adminEmail = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value.AdminEmail;

        await DatabaseSeeder.SeedAsync(factory.Services);

        Assert.Equal(DatabaseSeeder.Categories.Count, await SeededCategories(dbContext).CountAsync());
        Assert.Equal(DatabaseSeeder.Cars.Count, await SeededCars(dbContext).CountAsync());
        // Other tests add their own users to the shared database, so only the seeded administrator is counted.
        Assert.Equal(1, await dbContext.Users.CountAsync(user => user.Email == adminEmail));
        Assert.Equal(Roles.All.Count, await dbContext.Roles.CountAsync());
    }

    // Other tests add their own categories and cars to the shared database, so only the seeded ones are counted;
    // names and registration numbers are unique, so a second seeding that duplicated them would fail outright.
    private static IQueryable<Category> SeededCategories(AppDbContext dbContext)
    {
        var names = DatabaseSeeder.Categories.Select(category => category.Name).ToList();

        return dbContext.Categories.Where(category => names.Contains(category.Name));
    }

    private static IQueryable<Car> SeededCars(AppDbContext dbContext)
    {
        var registrationNumbers = DatabaseSeeder.Cars.Select(car => car.RegistrationNumber).ToList();

        return dbContext.Cars.Where(car => registrationNumbers.Contains(car.RegistrationNumber));
    }
}
