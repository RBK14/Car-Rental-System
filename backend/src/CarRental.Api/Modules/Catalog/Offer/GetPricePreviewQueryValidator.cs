using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Validates <see cref="GetPricePreviewQuery"/>: the category id and the rental period (RB-02). Whether the category
/// exists is checked by the endpoint.
/// </summary>
internal sealed class GetPricePreviewQueryValidator : AbstractValidator<GetPricePreviewQuery>
{
    public GetPricePreviewQueryValidator()
    {
        RuleFor(query => query.CategoryId)
            .Must(categoryId => categoryId is > 0)
            .WithError(Errors.Catalog.CategoryIdRequired);

        RuleFor(query => query)
            .Must(query => RentalPeriod.IsValid(query.From, query.To))
            .WithError(Errors.Catalog.InvalidDateRange)
            .OverridePropertyName(nameof(GetPricePreviewQuery.To));
    }
}
