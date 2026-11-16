using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// FluentValidation rule of the role given to a back-office account, shared by account creation and role change.
/// </summary>
internal static class StaffRoleRule
{
    /// <summary>
    /// Required <see cref="Roles.Staff"/> or <see cref="Roles.Admin"/>, matched exactly. Customers sign up themselves,
    /// so administrators neither create customer accounts nor turn accounts into customers.
    /// </summary>
    public static IRuleBuilderOptions<T, string> StaffRole<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Identity.RoleRequired)
            .Must(IsStaffRole).WithError(Errors.Identity.InvalidStaffRole);
    }

    /// <summary><see langword="true"/> for <see cref="Roles.Staff"/> and <see cref="Roles.Admin"/>.</summary>
    public static bool IsStaffRole(string? role) => role is Roles.Staff or Roles.Admin;
}
