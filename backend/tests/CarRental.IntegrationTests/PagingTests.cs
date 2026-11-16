using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel.Paging;
using CarRental.IntegrationTests.Infrastructure;

namespace CarRental.IntegrationTests;

/// <summary>
/// <see cref="PagingQueryableExtensions.ToPagedAsync{T}"/> translated by EF Core and run on PostgreSQL.
/// </summary>
[Collection(ApiTestGroup.Name)]
public class PagingTests(CarRentalApiFactory factory)
{
    private static readonly SortMap<Category> Sort = new SortMap<Category>(category => category.Id)
        .Add("name", category => category.Name)
        .Add("dailyRate", category => category.DailyRate)
        .Default("name");

    [Fact]
    public async Task ToPagedAsync_ReturnsRequestedPageAndTotalCount()
    {
        await using var db = await BeginAsync();
        var ids = await InsertCategoriesAsync(db, 100m, 300m, 200m, 300m, 150m);
        await using var dbContext = await db.CreateDbContextAsync();
        var query = dbContext.Categories.Where(category => ids.Contains(category.Id));

        var page = await query.ToPagedAsync(new PageQuery(Page: 2, PageSize: 2, Sort: "-dailyRate"), Sort);

        Assert.Equal(5, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        // 300 (ids[1]), 300 (ids[3]) | 200 (ids[2]), 150 (ids[4]) | 100 (ids[0]); equal rates ordered by id.
        Assert.Equal([ids[2], ids[4]], page.Items.Select(category => category.Id));
    }

    [Fact]
    public async Task ToPagedAsync_PastLastPage_ReturnsEmptyItemsWithTotalCount()
    {
        await using var db = await BeginAsync();
        var ids = await InsertCategoriesAsync(db, 100m, 200m);
        await using var dbContext = await db.CreateDbContextAsync();
        var query = dbContext.Categories.Where(category => ids.Contains(category.Id));

        var page = await query.ToPagedAsync(new PageQuery(Page: int.MaxValue, PageSize: PageQuery.MaxPageSize), Sort);

        Assert.Empty(page.Items);
        Assert.Equal(2, page.TotalCount);
    }

    [Theory]
    [InlineData(0, 20, null)]
    [InlineData(1, 101, null)]
    [InlineData(1, 20, "id")]
    public async Task ToPagedAsync_WithUnvalidatedQuery_Throws(int page, int pageSize, string? sort)
    {
        await using var db = await BeginAsync();
        await using var dbContext = await db.CreateDbContextAsync();

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            dbContext.Categories.ToPagedAsync(new PageQuery(page, pageSize, sort), Sort));
    }

    private static async Task<long[]> InsertCategoriesAsync(DatabaseScenario db, params decimal[] dailyRates)
    {
        var ids = new long[dailyRates.Length];
        for (var i = 0; i < dailyRates.Length; i++)
        {
            ids[i] = await db.InsertCategoryAsync(dailyRates[i]);
        }

        return ids;
    }

    private Task<DatabaseScenario> BeginAsync()
    {
        _ = factory.Services;

        return DatabaseScenario.BeginAsync(factory.ConnectionString);
    }
}
