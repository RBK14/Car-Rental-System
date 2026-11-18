using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Validates <see cref="ReplaceCarRequest"/>: car id is required.
/// </summary>
internal sealed class ReplaceCarRequestValidator : AbstractValidator<ReplaceCarRequest>
{
    public ReplaceCarRequestValidator()
    {
        RuleFor(request => request.CarId)
            .NotNull().WithError(Errors.Reservations.CarIdRequired);
    }
}
