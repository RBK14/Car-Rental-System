using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Public interfaces of the Fleet module, as other modules use them: <see cref="ICarCatalog"/> and
/// <see cref="ICarUsage"/>.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class FleetModuleInterfacesTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Catalog_Find_ReturnsTheCarWithMakeModelCategoryRateAndEquipment()
    {
        var seeded = await InsertCarAsync(dailyRate: 219.50m, equipment: ["Zeta", "Alfa"]);
        await using var scope = factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICarCatalog>();

        var car = await catalog.FindAsync(seeded.CarId, CancellationToken.None);

        Assert.NotNull(car);
        Assert.Equal(seeded.RegistrationNumber, car.RegistrationNumber);
        Assert.Equal($"Make {seeded.Token}", car.Make);
        Assert.Equal($"Model {seeded.Token}", car.Model);
        Assert.Equal($"Category {seeded.Token}", car.Category);
        Assert.Equal(219.50m, car.DailyRate);
        Assert.Equal(Transmission.Automatic, car.Transmission);
        Assert.Equal(Drivetrain.Awd, car.Drivetrain);
        Assert.Equal(FuelType.Hybrid, car.FuelType);
        Assert.Equal(7, car.Seats);
        Assert.Equal(12_345, car.Mileage);
        Assert.Equal(CarStatus.Available, car.Status);
        Assert.Null(car.PhotoUrl);
        Assert.Equal(
            [$"Alfa {seeded.Token}", $"Zeta {seeded.Token}"],
            car.Equipment.Select(item => item.Name));
    }

    [Fact]
    public async Task Catalog_Find_UnknownId_ReturnsNull()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICarCatalog>();

        Assert.Null(await catalog.FindAsync(long.MaxValue, CancellationToken.None));
    }

    [Fact]
    public async Task Catalog_Cars_CanBeFilteredSortedAndPagedInTheDatabase()
    {
        var first = await InsertCarAsync(dailyRate: 100m);
        var second = await InsertCarAsync(dailyRate: 300m);
        var ids = new[] { first.CarId, second.CarId };
        await using var scope = factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICarCatalog>();

        var cars = await catalog.Cars
            .Where(car => ids.Contains(car.Id) && car.Status == CarStatus.Available && car.DailyRate >= 100m)
            .OrderByDescending(car => car.DailyRate)
            .ThenBy(car => car.Make)
            .Skip(0)
            .Take(1)
            .ToListAsync();

        Assert.Equal(second.CarId, Assert.Single(cars).Id);
    }

    [Fact]
    public async Task Catalog_Find_ExposesThePhotoUrl()
    {
        var seeded = await InsertCarAsync(photoPath: "cars/photo.png");
        await using var scope = factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICarCatalog>();

        var car = await catalog.FindAsync(seeded.CarId, CancellationToken.None);

        Assert.Equal("/media/cars/photo.png", car!.PhotoUrl);
    }

    [Fact]
    public async Task Catalog_GetCarCountsByCategory_CountsEveryStatusAndOmitsEmptyCategories()
    {
        var available = await InsertCarAsync();
        var retired = await InsertCarAsync(status: CarStatus.Retired);
        await using var scope = factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICarCatalog>();
        var emptyCategoryId = long.MaxValue;

        var counts = await catalog.GetCarCountsByCategoryAsync(
            [available.CategoryId, retired.CategoryId, emptyCategoryId],
            CancellationToken.None);

        Assert.Equal(1, counts[available.CategoryId]);
        Assert.Equal(1, counts[retired.CategoryId]);
        Assert.False(counts.ContainsKey(emptyCategoryId));
    }

    [Fact]
    public async Task Usage_MarkUnavailable_SetsTheStatusAndRecordsHistory()
    {
        var seeded = await InsertCarAsync();
        var userId = await CreateUserIdAsync();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

            var result = await usage.MarkUnavailableAsync(seeded.CarId, "  Damaged bumper  ", userId, CancellationToken.None);

            Assert.False(result.IsError);
        }

        await using var verification = factory.Services.CreateAsyncScope();
        var dbContext = verification.ServiceProvider.GetRequiredService<AppDbContext>();
        var car = await dbContext.Cars.AsNoTracking().SingleAsync(existing => existing.Id == seeded.CarId);
        var history = await dbContext.CarStatusHistory.AsNoTracking().SingleAsync(entry => entry.CarId == seeded.CarId);

        Assert.Equal(CarStatus.Unavailable, car.Status);
        Assert.Equal("Damaged bumper", car.UnavailableReason);
        Assert.Equal(CarStatus.Available, history.FromStatus);
        Assert.Equal(CarStatus.Unavailable, history.ToStatus);
        Assert.Equal("Damaged bumper", history.Reason);
        Assert.Equal(userId, history.ChangedBy);
    }

    [Fact]
    public async Task Usage_MarkUnavailable_SameReasonAgain_RecordsNothingMore()
    {
        var seeded = await InsertCarAsync();
        var userId = await CreateUserIdAsync();

        foreach (var _ in Enumerable.Range(0, 2))
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

            Assert.False((await usage.MarkUnavailableAsync(seeded.CarId, "Service", userId, CancellationToken.None)).IsError);
        }

        await using var verification = factory.Services.CreateAsyncScope();
        var dbContext = verification.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(1, await dbContext.CarStatusHistory.CountAsync(entry => entry.CarId == seeded.CarId));
    }

    [Fact]
    public async Task Usage_MarkUnavailable_UnknownCar_ReturnsCarNotFound()
    {
        var userId = await CreateUserIdAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

        var result = await usage.MarkUnavailableAsync(long.MaxValue, "Service", userId, CancellationToken.None);

        Assert.Equal("Fleet.CarNotFound", result.FirstError.Code);
    }

    [Theory]
    [InlineData("", "Fleet.UnavailableReasonRequired")]
    [InlineData("   ", "Fleet.UnavailableReasonRequired")]
    public async Task Usage_MarkUnavailable_BlankReason_ReturnsReasonRequired(string reason, string code)
    {
        var seeded = await InsertCarAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

        var result = await usage.MarkUnavailableAsync(seeded.CarId, reason, changedBy: 1, CancellationToken.None);

        Assert.Equal(code, result.FirstError.Code);
    }

    [Fact]
    public async Task Usage_MarkUnavailable_ReasonTooLong_ReturnsReasonTooLong()
    {
        var seeded = await InsertCarAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

        var result = await usage.MarkUnavailableAsync(seeded.CarId, new string('a', 501), changedBy: 1, CancellationToken.None);

        Assert.Equal("Fleet.UnavailableReasonTooLong", result.FirstError.Code);
    }

    [Fact]
    public async Task Usage_RecordMileage_WhenHigher_UpdatesTheCar()
    {
        var seeded = await InsertCarAsync();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

            Assert.False((await usage.RecordMileageAsync(seeded.CarId, 20_000, CancellationToken.None)).IsError);
        }

        await using var verification = factory.Services.CreateAsyncScope();
        var car = await verification.ServiceProvider.GetRequiredService<AppDbContext>().Cars.AsNoTracking()
            .SingleAsync(existing => existing.Id == seeded.CarId);
        Assert.Equal(20_000, car.Mileage);
    }

    [Fact]
    public async Task Usage_RecordMileage_WhenEqual_LeavesUnchanged()
    {
        var seeded = await InsertCarAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

        Assert.False((await usage.RecordMileageAsync(seeded.CarId, 12_345, CancellationToken.None)).IsError);

        await using var verification = factory.Services.CreateAsyncScope();
        var car = await verification.ServiceProvider.GetRequiredService<AppDbContext>().Cars.AsNoTracking()
            .SingleAsync(existing => existing.Id == seeded.CarId);
        Assert.Equal(12_345, car.Mileage);
    }

    [Fact]
    public async Task Usage_RecordMileage_UnknownCar_ReturnsCarNotFound()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

        var result = await usage.RecordMileageAsync(long.MaxValue, 1, CancellationToken.None);

        Assert.Equal("Fleet.CarNotFound", result.FirstError.Code);
    }

    [Fact]
    public async Task Usage_RecordMileage_Negative_ReturnsInvalidMileage()
    {
        var seeded = await InsertCarAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var usage = scope.ServiceProvider.GetRequiredService<ICarUsage>();

        var result = await usage.RecordMileageAsync(seeded.CarId, -1, CancellationToken.None);

        Assert.Equal("Fleet.InvalidMileage", result.FirstError.Code);
    }

    /// <summary>Inserts a car with its own make, model, category and equipment, all named after a unique token.</summary>
    private async Task<(long CarId, long CategoryId, string RegistrationNumber, string Token)> InsertCarAsync(
        decimal dailyRate = 150m,
        string[]? equipment = null,
        string? photoPath = null,
        CarStatus status = CarStatus.Available)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var token = TestAccounts.NewToken();

        var make = new Make($"Make {token}");
        var category = new Category($"Category {token}", dailyRate);
        var items = (equipment ?? []).Select(name => new Equipment($"{name} {token}")).ToList();
        dbContext.AddRange(make, category);
        dbContext.AddRange(items);
        await dbContext.SaveChangesAsync();

        var model = new Model(make.Id, $"Model {token}");
        dbContext.Add(model);
        await dbContext.SaveChangesAsync();

        var car = new Car(
            $"T {token}", model.Id, category.Id, Transmission.Automatic, Drivetrain.Awd, FuelType.Hybrid, seats: 7, mileage: 12_345);
        car.ReplaceEquipment(items);
        if (photoPath is not null)
        {
            car.SetPhoto(photoPath);
        }

        dbContext.Add(car);
        await dbContext.SaveChangesAsync();

        if (status != CarStatus.Available)
        {
            var changedBy = await dbContext.Users.Select(user => user.Id).FirstAsync();
            dbContext.CarStatusHistory.Add(
                car.ChangeStatus(status, reason: null, changedBy, DateTimeOffset.UtcNow));
            await dbContext.SaveChangesAsync();
        }

        return (car.Id, category.Id, car.RegistrationNumber, token);
    }

    private async Task<long> CreateUserIdAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var user = await TestUsers.CreateAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            Roles.Staff);

        return user.Id;
    }
}
