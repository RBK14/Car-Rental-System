using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Validates <see cref="SaveCarRequest"/>. Whether the model, category and equipment exist is checked by the endpoint,
/// against the database.
/// </summary>
internal sealed class SaveCarRequestValidator : AbstractValidator<SaveCarRequest>
{
    public SaveCarRequestValidator()
    {
        RuleFor(request => request.RegistrationNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Fleet.RegistrationNumberRequired)
            .Must(number => RegistrationNumber.Normalize(number).Length <= CarConfiguration.RegistrationNumberMaxLength)
            .WithError(Errors.Fleet.RegistrationNumberTooLong);

        // The enums are nullable so that a missing value is an error instead of silently becoming the first member.
        RuleFor(request => request.Transmission)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithError(Errors.Fleet.InvalidTransmission)
            .IsInEnum().WithError(Errors.Fleet.InvalidTransmission);

        RuleFor(request => request.Drivetrain)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithError(Errors.Fleet.InvalidDrivetrain)
            .IsInEnum().WithError(Errors.Fleet.InvalidDrivetrain);

        RuleFor(request => request.FuelType)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithError(Errors.Fleet.InvalidFuelType)
            .IsInEnum().WithError(Errors.Fleet.InvalidFuelType);

        RuleFor(request => request.Seats)
            .InclusiveBetween(Car.MinSeats, Car.MaxSeats)
            .WithError(Errors.Fleet.SeatsOutOfRange);

        RuleFor(request => request.Mileage)
            .GreaterThanOrEqualTo(0)
            .WithError(Errors.Fleet.InvalidMileage);
    }
}
