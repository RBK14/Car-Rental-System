using FluentValidation;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Validates <see cref="CreateCategoryRequest"/>. Each property reports at most one error, the first rule it breaks.
/// </summary>
internal sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(request => request.Name).CategoryName();
        RuleFor(request => request.DailyRate).DailyRate();
    }
}
