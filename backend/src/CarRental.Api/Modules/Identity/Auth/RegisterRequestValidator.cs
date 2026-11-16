using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Identity.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Validates <see cref="RegisterRequest"/>. Each property reports at most one error, the first rule it breaks.
/// The password is checked against the same Identity options that <c>UserManager</c> enforces.
/// </summary>
internal sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    private const int MinPhoneDigits = 9;
    private const int MaxPhoneDigits = 15;

    public RegisterRequestValidator(IOptions<IdentityOptions> identityOptions)
    {
        ArgumentNullException.ThrowIfNull(identityOptions);
        var passwordOptions = identityOptions.Value.Password;

        RuleFor(request => request.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.EmailRequired)
            .MaximumLength(IdentityModelConfiguration.EmailMaxLength).WithError(Errors.Identity.EmailTooLong)
            .EmailAddress().WithError(Errors.Identity.InvalidEmail);

        RuleFor(request => request.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.PasswordRequired)
            .Must(password => PasswordPolicy.IsSatisfiedBy(password, passwordOptions)).WithError(Errors.Identity.PasswordTooWeak);

        RuleFor(request => request.FirstName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.FirstNameRequired)
            .MaximumLength(IdentityModelConfiguration.NameMaxLength).WithError(Errors.Identity.FirstNameTooLong);

        RuleFor(request => request.LastName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.LastNameRequired)
            .MaximumLength(IdentityModelConfiguration.NameMaxLength).WithError(Errors.Identity.LastNameTooLong);

        RuleFor(request => request.PhoneNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.PhoneNumberRequired)
            .Must(IsValidPhoneNumber).WithError(Errors.Identity.InvalidPhoneNumber);
    }

    // Optional leading '+', then only digits, spaces and hyphens, with 9 to 15 digits in total.
    private static bool IsValidPhoneNumber(string phoneNumber)
    {
        var digits = phoneNumber.StartsWith('+') ? phoneNumber.AsSpan(1) : phoneNumber.AsSpan();
        var digitCount = 0;

        foreach (var character in digits)
        {
            if (char.IsAsciiDigit(character))
            {
                digitCount++;
            }
            else if (character is not (' ' or '-'))
            {
                return false;
            }
        }

        return digitCount is >= MinPhoneDigits and <= MaxPhoneDigits;
    }
}
