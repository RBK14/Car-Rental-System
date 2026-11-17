using FluentValidation;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Validates <see cref="ChangeDailyRateRequest"/>. Reports at most one error, the first rule the rate breaks.
/// </summary>
internal sealed class ChangeDailyRateRequestValidator : AbstractValidator<ChangeDailyRateRequest>
{
    public ChangeDailyRateRequestValidator()
    {
        RuleFor(request => request.DailyRate).DailyRate();
    }
}
