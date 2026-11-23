using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.SharedKernel;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Shared reads for the category endpoints.
/// </summary>
internal static class CategoryQueries
{
    public static async Task<ErrorOr<CategoryResponse>> FindResponseAsync(
        AppDbContext dbContext,
        ICarCatalog carCatalog,
        long id,
        CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);

        if (category is null)
        {
            return Errors.Catalog.CategoryNotFound;
        }

        var carCount = await CarCountAsync(carCatalog, id, cancellationToken);
        return ToResponse(category, carCount);
    }

    public static async Task<ErrorOr<Category>> FindTrackedAsync(
        AppDbContext dbContext,
        long id,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.FindAsync([id], cancellationToken) is not { } category)
        {
            return Errors.Catalog.CategoryNotFound;
        }

        return category;
    }

    public static async Task<int> CarCountAsync(
        ICarCatalog carCatalog,
        long categoryId,
        CancellationToken cancellationToken)
    {
        var counts = await carCatalog.GetCarCountsByCategoryAsync([categoryId], cancellationToken);
        return counts.GetValueOrDefault(categoryId);
    }

    public static CategoryResponse ToResponse(Category category, int carCount) =>
        new(category.Id, category.Name, category.DailyRate, carCount);

    public static CategoryLookupResponse ToLookupResponse(Category category) =>
        new(category.Id, category.Name);
}
