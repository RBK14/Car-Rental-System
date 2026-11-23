using CarRental.Api.SharedKernel.Paging;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Validates <see cref="ListCategoriesQuery"/>: paging and sorting against the category list sort fields.
/// </summary>
internal sealed class ListCategoriesQueryValidator : PageQueryValidator<ListCategoriesQuery>
{
    public ListCategoriesQueryValidator()
        : base(ListCategories.Sorts)
    {
    }
}
