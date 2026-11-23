using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Validates <see cref="ChangeCarStatusRequest"/>: a known status, and a reason when the car becomes unavailable.
/// </summary>
internal sealed class ChangeCarStatusRequestValidator : AbstractValidator<ChangeCarStatusRequest>
{
    public ChangeCarStatusRequestValidator()
    {
        RuleFor(request => request.Status)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithError(Errors.Fleet.InvalidStatus)
            .IsInEnum().WithError(Errors.Fleet.InvalidStatus);

        // The reason of the other statuses is ignored, so it is not validated for them.
        RuleFor(request => request.Reason)
            .Cascade(CascadeMode.Stop)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithError(Errors.Fleet.UnavailableReasonRequired)
            .Must(reason => reason!.Trim().Length <= CarConfiguration.UnavailableReasonMaxLength)
            .WithError(Errors.Fleet.UnavailableReasonTooLong)
            .When(request => request.Status == CarStatus.Unavailable);
    }
}
