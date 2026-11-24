using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// Validates <see cref="GetCatalogCarQuery"/>: the rental period (RB-02).
/// </summary>
internal sealed class GetCatalogCarQueryValidator : AbstractValidator<GetCatalogCarQuery>
{
    public GetCatalogCarQueryValidator()
    {
        RuleFor(query => query)
            .Must(query => RentalPeriod.IsValid(query.From, query.To))
            .WithError(Errors.Catalog.InvalidDateRange)
            .OverridePropertyName(nameof(GetCatalogCarQuery.To));
    }
}
