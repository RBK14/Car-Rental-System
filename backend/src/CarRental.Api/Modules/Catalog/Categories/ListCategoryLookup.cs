using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Categories for the staff car form: the whole list, in alphabetical order, with id and name only.
/// </summary>
internal static class ListCategoryLookup
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("ListCategoryLookup");

    private static async Task<Ok<List<CategoryLookupResponse>>> HandleAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .ThenBy(category => category.Id)
            .Select(category => new CategoryLookupResponse(category.Id, category.Name))
            .ToListAsync(cancellationToken));
}
