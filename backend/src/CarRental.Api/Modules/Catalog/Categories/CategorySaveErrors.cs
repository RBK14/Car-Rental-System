using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Unique name collisions (case-insensitive index <c>ix_categories_name</c>) become
/// <see cref="Errors.Catalog.CategoryNameTaken"/>.
/// </summary>
internal static class CategorySaveErrors
{
    public static readonly DatabaseErrorMap NameTaken = new DatabaseErrorMap()
        .OnConstraint("ix_categories_name", Errors.Catalog.CategoryNameTaken);
}
