using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Validates <see cref="HandoverProtocolRequest"/>: mileage, energy level and note length.
/// </summary>
internal sealed class HandoverProtocolRequestValidator : AbstractValidator<HandoverProtocolRequest>
{
    public HandoverProtocolRequestValidator() =>
        this.AddMileageEnergyAndNote(
            request => request.Mileage,
            request => request.EnergyLevel,
            request => request.Note);
}
