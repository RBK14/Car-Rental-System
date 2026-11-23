using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Public interface of the Catalog module, as other modules use it: <see cref="IPriceList"/>.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CatalogModuleInterfacesTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task PriceList_Categories_ReturnsCategoriesWithDailyRates()
    {
        var first = await InsertCategoryAsync(dailyRate: 100m);
        var second = await InsertCategoryAsync(dailyRate: 300m);
        var ids = new[] { first.Id, second.Id };
        await using var scope = factory.Services.CreateAsyncScope();
        var priceList = scope.ServiceProvider.GetRequiredService<IPriceList>();

        var categories = await priceList.Categories
            .Where(category => ids.Contains(category.Id))
            .OrderByDescending(category => category.DailyRate)
            .ToListAsync();

        Assert.Equal(2, categories.Count);
        Assert.Equal(second.Id, categories[0].Id);
        Assert.Equal(second.Name, categories[0].Name);
        Assert.Equal(300m, categories[0].DailyRate);
        Assert.Equal(first.Id, categories[1].Id);
        Assert.Equal(100m, categories[1].DailyRate);
    }

    [Fact]
    public async Task PriceList_Categories_CanBeFilteredById()
    {
        var category = await InsertCategoryAsync(dailyRate: 175.25m);
        await using var scope = factory.Services.CreateAsyncScope();
        var priceList = scope.ServiceProvider.GetRequiredService<IPriceList>();

        var found = await priceList.Categories.SingleOrDefaultAsync(existing => existing.Id == category.Id);

        Assert.NotNull(found);
        Assert.Equal(category.Name, found.Name);
        Assert.Equal(175.25m, found.DailyRate);
    }

    private async Task<(long Id, string Name)> InsertCategoryAsync(decimal dailyRate)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var token = TestAccounts.NewToken();
        var category = new Category($"Category {token}", dailyRate);

        dbContext.Add(category);
        await dbContext.SaveChangesAsync();

        return (category.Id, category.Name);
    }
}
