using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>All categories, paged and sorted (by default by name).</summary>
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
        CancellationToken cancellationToken)
    {
        var page = await dbContext.Categories.AsNoTracking()
            .ToPagedAsync(query, CategorySorts, cancellationToken);

        return TypedResults.Ok(page.Map(CategoryQueries.ToResponse));
    }
}
