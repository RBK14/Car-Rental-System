using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Validates <see cref="CarListQuery"/>: paging and sorting, the search length and the enum filters
/// (a number outside the enum binds, so it is rejected here).
/// </summary>
internal sealed class CarListQueryValidator : PageQueryValidator<CarListQuery>
{
    public CarListQueryValidator()
        : base(CarEndpoints.Sorts)
    {
        RuleFor(query => query.Search)
            .MaximumLength(LikePattern.SearchMaxLength)
            .WithError(Errors.Fleet.SearchTooLong);

        RuleFor(query => query.Status).IsInEnum().WithError(Errors.Fleet.InvalidStatus);
        RuleFor(query => query.Transmission).IsInEnum().WithError(Errors.Fleet.InvalidTransmission);
        RuleFor(query => query.FuelType).IsInEnum().WithError(Errors.Fleet.InvalidFuelType);
    }
}
