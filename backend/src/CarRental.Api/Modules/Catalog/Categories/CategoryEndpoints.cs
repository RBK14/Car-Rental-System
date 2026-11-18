using CarRental.Api.SharedKernel;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Category endpoints: administration (browsing, creating, renaming, rate changes, deleting unused categories) and the
/// staff lookup for the car form. Each mapping method is called on a route group that already requires its
/// authorization policy.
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

    /// <summary>Read-only category list for the staff car form.</summary>
    public static RouteGroupBuilder MapStaffCategoryEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListCategoryLookup.Map(group);

        return group;
    }
}
