using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Validates <see cref="HandoverProtocolRequest"/>: mileage, energy level and note length.
/// </summary>
internal sealed class HandoverProtocolRequestValidator : AbstractValidator<HandoverProtocolRequest>
{
    public HandoverProtocolRequestValidator()
    {
        RuleFor(request => request.Mileage)
            .NotNull().WithError(Errors.Reservations.MileageRequired)
            .GreaterThanOrEqualTo(0).WithError(Errors.Reservations.InvalidMileage);

        RuleFor(request => request.EnergyLevel)
            .NotNull().WithError(Errors.Reservations.EnergyLevelRequired)
            .InclusiveBetween(HandoverProtocol.MinEnergyLevel, HandoverProtocol.MaxEnergyLevel)
            .WithError(Errors.Reservations.InvalidEnergyLevel);

        RuleFor(request => request.Note)
            .MaximumLength(1000)
            .WithError(Errors.Reservations.NoteTooLong);
    }
}
