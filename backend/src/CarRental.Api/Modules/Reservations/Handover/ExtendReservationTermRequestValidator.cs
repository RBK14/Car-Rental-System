using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Handover;

/// <summary>
/// Validates <see cref="ExtendReservationTermRequest"/>: end is required; when a penalty is present, amount and
/// reason must both be set and the amount must fit <c>numeric(10,2)</c>.
/// </summary>
internal sealed class ExtendReservationTermRequestValidator : AbstractValidator<ExtendReservationTermRequest>
{
    public ExtendReservationTermRequestValidator()
    {
        RuleFor(request => request.EndAt)
            .NotNull().WithError(Errors.Reservations.EndAtRequired);

        RuleFor(request => request.PenaltyAmount)
            .Must(amount => amount is > 0 and <= Reservation.MaxPenaltyAmount
                && decimal.Round(amount.Value, 2) == amount.Value)
            .When(request => request.PenaltyAmount is not null)
            .WithError(Errors.Reservations.InvalidPenaltyAmount);

        RuleFor(request => request.PenaltyReason)
            .NotEmpty().WithError(Errors.Reservations.PenaltyReasonRequired)
            .When(request => request.PenaltyAmount is not null);

        RuleFor(request => request.PenaltyAmount)
            .NotNull().WithError(Errors.Reservations.PenaltyAmountRequired)
            .When(request => !string.IsNullOrWhiteSpace(request.PenaltyReason));

        RuleFor(request => request.PenaltyReason)
            .MaximumLength(500)
            .WithError(Errors.Reservations.PenaltyReasonTooLong)
            .When(request => request.PenaltyReason is not null);
    }
}
