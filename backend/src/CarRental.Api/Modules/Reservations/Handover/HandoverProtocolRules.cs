using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Shared FluentValidation rules for issue and return protocol fields.
/// </summary>
internal static class HandoverProtocolRules
{
    public static void AddMileageEnergyAndNote<T>(
        this AbstractValidator<T> validator,
        System.Linq.Expressions.Expression<Func<T, int?>> mileage,
        System.Linq.Expressions.Expression<Func<T, int?>> energyLevel,
        System.Linq.Expressions.Expression<Func<T, string?>> note)
    {
        validator.RuleFor(mileage)
            .NotNull().WithError(Errors.Reservations.MileageRequired)
            .GreaterThanOrEqualTo(0).WithError(Errors.Reservations.InvalidMileage);

        validator.RuleFor(energyLevel)
            .NotNull().WithError(Errors.Reservations.EnergyLevelRequired)
            .InclusiveBetween(HandoverProtocol.MinEnergyLevel, HandoverProtocol.MaxEnergyLevel)
            .WithError(Errors.Reservations.InvalidEnergyLevel);

        validator.RuleFor(note)
            .MaximumLength(1000)
            .WithError(Errors.Reservations.NoteTooLong);
    }
}
