using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>All categories, paged and sorted (by default by name), with the number of cars in each.</summary>
internal static class ListCategories
{
    private static readonly SortMap<Category> CategorySorts = new SortMap<Category>(category => category.Id)
        .Add("name", category => category.Name)
        .Add("dailyRate", category => category.DailyRate)
        .Default("name");

    /// <summary>Sort fields of the category list, for <see cref="ListCategoriesQueryValidator"/>.</summary>
    public static ISortFields Sorts => CategorySorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("ListCategories")
            .WithValidation<ListCategoriesQuery>();

    private static async Task<Ok<PagedResult<CategoryResponse>>> HandleAsync(
        [AsParameters] ListCategoriesQuery query,
        AppDbContext dbContext,
        ICarCatalog carCatalog,
        CancellationToken cancellationToken)
    {
        var page = await dbContext.Categories.AsNoTracking()
            .ToPagedAsync(query, CategorySorts, cancellationToken);

        var counts = await carCatalog.GetCarCountsByCategoryAsync(
            page.Items.Select(category => category.Id).ToArray(),
            cancellationToken);

        return TypedResults.Ok(page.Map(category =>
            CategoryQueries.ToResponse(category, counts.GetValueOrDefault(category.Id))));
    }
}
