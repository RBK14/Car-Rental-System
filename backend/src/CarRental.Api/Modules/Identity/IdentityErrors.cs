using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Identity.Persistence;

using ErrorOr;

namespace CarRental.Api.SharedKernel;

/// <summary>
/// Error catalogue of the Identity module: sign-up and sign-in failures and request validation errors.
/// </summary>
internal static partial class Errors
{
    /// <summary>
    /// Errors of the Identity module, with codes in the <c>Identity.&lt;Name&gt;</c> form.
    /// </summary>
    public static class Identity
    {
        public static readonly Error EmailTaken = Error.Conflict(
            "Identity.EmailTaken",
            "An account with this e-mail address already exists.");

        public static readonly Error InvalidCredentials = Error.Unauthorized(
            "Identity.InvalidCredentials",
            "The e-mail address or password is incorrect.");

        public static readonly Error LockedOut = Error.Unauthorized(
            "Identity.LockedOut",
            "The account is temporarily locked after too many failed sign-in attempts.");

        public static readonly Error EmailRequired = Error.Validation(
            "Identity.EmailRequired",
            "E-mail address is required.");

        public static readonly Error InvalidEmail = Error.Validation(
            "Identity.InvalidEmail",
            "E-mail address is not valid.");

        public static readonly Error EmailTooLong = Error.Validation(
            "Identity.EmailTooLong",
            $"E-mail address must be at most {IdentityModelConfiguration.EmailMaxLength} characters long.");

        public static readonly Error PasswordRequired = Error.Validation(
            "Identity.PasswordRequired",
            "Password is required.");

        public static readonly Error PasswordTooWeak = Error.Validation(
            "Identity.PasswordTooWeak",
            $"Password must be at least {SecurityServiceCollectionExtensions.MinPasswordLength} characters long "
                + "and contain an uppercase letter, a lowercase letter, a digit and a special character.");

        public static readonly Error FirstNameRequired = Error.Validation(
            "Identity.FirstNameRequired",
            "First name is required.");

        public static readonly Error FirstNameTooLong = Error.Validation(
            "Identity.FirstNameTooLong",
            $"First name must be at most {IdentityModelConfiguration.NameMaxLength} characters long.");

        public static readonly Error LastNameRequired = Error.Validation(
            "Identity.LastNameRequired",
            "Last name is required.");

        public static readonly Error LastNameTooLong = Error.Validation(
            "Identity.LastNameTooLong",
            $"Last name must be at most {IdentityModelConfiguration.NameMaxLength} characters long.");

        public static readonly Error PhoneNumberRequired = Error.Validation(
            "Identity.PhoneNumberRequired",
            "Phone number is required.");

        public static readonly Error InvalidPhoneNumber = Error.Validation(
            "Identity.InvalidPhoneNumber",
            "Phone number must contain 9 to 15 digits and may start with '+'. Spaces and hyphens are allowed.");
    }
}
