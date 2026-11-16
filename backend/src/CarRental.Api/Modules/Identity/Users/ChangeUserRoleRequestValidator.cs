using FluentValidation;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Validates <see cref="ChangeUserRoleRequest"/>: the role must be <c>Staff</c> or <c>Admin</c>.
/// </summary>
internal sealed class ChangeUserRoleRequestValidator : AbstractValidator<ChangeUserRoleRequest>
{
    public ChangeUserRoleRequestValidator()
    {
        RuleFor(request => request.Role).StaffRole();
    }
}
