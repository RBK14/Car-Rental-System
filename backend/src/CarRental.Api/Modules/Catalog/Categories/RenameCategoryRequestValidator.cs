using FluentValidation;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Validates <see cref="RenameCategoryRequest"/>. Reports at most one error, the first rule the name breaks.
/// </summary>
internal sealed class RenameCategoryRequestValidator : AbstractValidator<RenameCategoryRequest>
{
    public RenameCategoryRequestValidator()
    {
        RuleFor(request => request.Name).CategoryName();
    }
}
