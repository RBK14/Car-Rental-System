using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Validates <see cref="ReturnCarRequest"/>: mileage, energy level and note length.
/// </summary>
internal sealed class ReturnCarRequestValidator : AbstractValidator<ReturnCarRequest>
{
    public ReturnCarRequestValidator() =>
        this.AddMileageEnergyAndNote(
            request => request.Mileage,
            request => request.EnergyLevel,
            request => request.Note);
}
