using CarRental.Api.SharedKernel.Paging;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Validates <see cref="CategoryListQuery"/>: paging and sorting against the category list sort fields.
/// </summary>
internal sealed class CategoryListQueryValidator : PageQueryValidator<CategoryListQuery>
{
    public CategoryListQueryValidator()
        : base(CategoryEndpoints.Sorts)
    {
    }
}
