using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Validates <see cref="UpdateReservationNotesRequest"/>: notes length.
/// </summary>
internal sealed class UpdateReservationNotesRequestValidator : AbstractValidator<UpdateReservationNotesRequest>
{
    public UpdateReservationNotesRequestValidator()
    {
        RuleFor(request => request.Notes)
            .MaximumLength(1000)
            .WithError(Errors.Reservations.NotesTooLong);
    }
}
