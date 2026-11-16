using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Identity.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Accounts;

/// <summary>
/// FluentValidation rules of account properties, shared by the validators of requests that create accounts.
/// Each rule reports at most one error, the first it breaks, with the code of the Identity error catalogue.
/// </summary>
internal static class AccountRules
{
    private const int MinPhoneDigits = 9;
    private const int MaxPhoneDigits = 15;

    /// <summary>Required e-mail address of at most <see cref="IdentityModelConfiguration.EmailMaxLength"/> characters.</summary>
    public static IRuleBuilderOptions<T, string> AccountEmail<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.EmailRequired)
            .MaximumLength(IdentityModelConfiguration.EmailMaxLength).WithError(Errors.Identity.EmailTooLong)
            .EmailAddress().WithError(Errors.Identity.InvalidEmail);
    }

    /// <summary>Required password that satisfies the Identity <paramref name="passwordOptions"/>.</summary>
    public static IRuleBuilderOptions<T, string> AccountPassword<T>(
        this IRuleBuilderInitial<T, string> ruleBuilder,
        PasswordOptions passwordOptions)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(passwordOptions);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.PasswordRequired)
            .Must(password => PasswordPolicy.IsSatisfiedBy(password, passwordOptions)).WithError(Errors.Identity.PasswordTooWeak);
    }

    /// <summary>Required first name of at most <see cref="IdentityModelConfiguration.NameMaxLength"/> characters.</summary>
    public static IRuleBuilderOptions<T, string> FirstName<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.FirstNameRequired)
            .MaximumLength(IdentityModelConfiguration.NameMaxLength).WithError(Errors.Identity.FirstNameTooLong);
    }

    /// <summary>Required last name of at most <see cref="IdentityModelConfiguration.NameMaxLength"/> characters.</summary>
    public static IRuleBuilderOptions<T, string> LastName<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.LastNameRequired)
            .MaximumLength(IdentityModelConfiguration.NameMaxLength).WithError(Errors.Identity.LastNameTooLong);
    }

    /// <summary>Required phone number: optional leading '+', 9 to 15 digits, spaces and hyphens allowed.</summary>
    public static IRuleBuilderOptions<T, string> RequiredPhoneNumber<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.PhoneNumberRequired)
            .Must(IsValidPhoneNumber).WithError(Errors.Identity.InvalidPhoneNumber);
    }

    /// <summary>
    /// Optional phone number: <see langword="null"/> or empty is accepted, otherwise the format of
    /// <see cref="RequiredPhoneNumber{T}"/> applies.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> OptionalPhoneNumber<T>(this IRuleBuilderInitial<T, string?> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .Must(phoneNumber => string.IsNullOrEmpty(phoneNumber) || IsValidPhoneNumber(phoneNumber))
            .WithError(Errors.Identity.InvalidPhoneNumber);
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
