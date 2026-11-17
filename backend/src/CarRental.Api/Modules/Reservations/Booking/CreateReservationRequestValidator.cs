using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Validates the shape of <see cref="CreateReservationRequest"/>. Availability and “start in the past” are checked
/// in the endpoint and the domain.
/// </summary>
internal sealed class CreateReservationRequestValidator : AbstractValidator<CreateReservationRequest>
{
    public CreateReservationRequestValidator()
    {
        RuleFor(request => request.CarId)
            .NotNull()
            .WithError(Errors.Reservations.CarIdRequired);

        RuleFor(request => request.StartAt)
            .NotNull()
            .WithError(Errors.Reservations.StartAtRequired);

        RuleFor(request => request.EndAt)
            .NotNull()
            .WithError(Errors.Reservations.EndAtRequired);

        RuleFor(request => request.EndAt)
            .GreaterThan(request => request.StartAt)
            .When(request => request.StartAt is not null && request.EndAt is not null)
            .WithError(Errors.Reservations.InvalidEndAt);

        RuleFor(request => request.AcceptTerms)
            .Equal(true)
            .WithError(Errors.Reservations.TermsNotAccepted);
    }
}
