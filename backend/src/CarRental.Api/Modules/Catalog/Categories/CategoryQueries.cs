using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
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
        long id,
        CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);

        return category is null ? Errors.Catalog.CategoryNotFound : ToResponse(category);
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

    public static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name, category.DailyRate);
}
