using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// Validates <see cref="SearchCarsQuery"/>: the rental period (RB-02), paging and sorting, and the filters
/// (a number outside an enum binds, so it is rejected here).
/// </summary>
internal sealed class SearchCarsQueryValidator : PageQueryValidator<SearchCarsQuery>
{
    public SearchCarsQueryValidator()
        : base(SearchCars.Sorts)
    {
        RuleFor(query => query)
            .Must(query => RentalPeriod.IsValid(query.From, query.To))
            .WithError(Errors.Catalog.InvalidDateRange)
            .OverridePropertyName(nameof(SearchCarsQuery.To));

        RuleFor(query => query.PriceMin).GreaterThan(0).WithError(Errors.Catalog.InvalidPriceMin);
        RuleFor(query => query.PriceMin)
            .LessThanOrEqualTo(query => query.PriceMax)
            .When(query => query.PriceMin is not null && query.PriceMax is not null)
            .WithError(Errors.Catalog.InvalidPriceRange);
        RuleFor(query => query.PriceMax).GreaterThan(0).WithError(Errors.Catalog.InvalidPriceMax);
        RuleFor(query => query.Seats).GreaterThan(0).WithError(Errors.Catalog.InvalidSeats);
        RuleFor(query => query.Transmission).IsInEnum().WithError(Errors.Catalog.InvalidTransmission);
        RuleFor(query => query.Drivetrain).IsInEnum().WithError(Errors.Catalog.InvalidDrivetrain);
        RuleFor(query => query.FuelType).IsInEnum().WithError(Errors.Catalog.InvalidFuelType);
    }
}
