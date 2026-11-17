using CarRental.Api.SharedKernel;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Category administration: browsing, creating, renaming, changing the daily rate and deleting unused categories.
/// Mapped into the admin route group, whose policy authorizes every endpoint here.
/// </summary>
/// <remarks>
/// Changing the daily rate affects only new reservations; existing ones keep the rate stored at creation (RB-07).
/// Deletion is blocked by the foreign keys from cars and reservations; the database maps those to
/// <see cref="Errors.Catalog.CategoryInUse"/>.
/// </remarks>
internal static class CategoryEndpoints
{
    public static RouteGroupBuilder MapCategoryEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListCategories.Map(group);
        GetCategory.Map(group);
        CreateCategory.Map(group);
        RenameCategory.Map(group);
        ChangeCategoryDailyRate.Map(group);
        DeleteCategory.Map(group);

        return group;
    }
}
