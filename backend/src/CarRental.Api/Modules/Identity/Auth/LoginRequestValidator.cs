using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Validates <see cref="LoginRequest"/> for presence only; format rules are not applied on sign-in so that
/// unknown or legacy credentials get the same generic <c>InvalidCredentials</c> response.
/// </summary>
internal sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty().WithError(Errors.Identity.EmailRequired);

        RuleFor(request => request.Password)
            .NotEmpty().WithError(Errors.Identity.PasswordRequired);
    }
}
