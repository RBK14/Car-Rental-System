using CarRental.Api.Modules.Identity.Accounts;

using FluentValidation;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Validates <see cref="CreateStaffUserRequest"/>. Each property reports at most one error, the first rule it breaks.
/// The password is checked against the same Identity options that <c>UserManager</c> enforces.
/// </summary>
internal sealed class CreateStaffUserRequestValidator : AbstractValidator<CreateStaffUserRequest>
{
    public CreateStaffUserRequestValidator(IOptions<IdentityOptions> identityOptions)
    {
        ArgumentNullException.ThrowIfNull(identityOptions);
        var passwordOptions = identityOptions.Value.Password;

        RuleFor(request => request.Email).AccountEmail();
        RuleFor(request => request.Password).AccountPassword(passwordOptions);
        RuleFor(request => request.FirstName).FirstName();
        RuleFor(request => request.LastName).LastName();
        RuleFor(request => request.PhoneNumber).OptionalPhoneNumber();
        RuleFor(request => request.Role).StaffRole();
    }
}
