using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// FluentValidation rules of fleet lookup names, shared by the make, model and equipment validators.
/// Each rule reports at most one error, the first it breaks, with the code of the Fleet error catalogue.
/// </summary>
internal static class LookupRules
{
    /// <summary>Required display name of at most <see cref="Make.NameMaxLength"/> characters.</summary>
    public static IRuleBuilderOptions<T, string> LookupName<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Fleet.LookupNameRequired)
            .MaximumLength(Make.NameMaxLength).WithError(Errors.Fleet.LookupNameTooLong);
    }
}
