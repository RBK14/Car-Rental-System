using CarRental.Api.Modules.Identity.Accounts;

using FluentValidation;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Validates <see cref="UpdateProfileRequest"/> with the same rules and error codes as registration. Each property
/// reports at most one error, the first rule it breaks.
/// </summary>
internal sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(request => request.FirstName).FirstName();
        RuleFor(request => request.LastName).LastName();
        RuleFor(request => request.PhoneNumber).RequiredPhoneNumber();
    }
}
