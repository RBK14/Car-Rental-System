using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// FluentValidation rules of category properties, shared by the create, rename and rate validators.
/// Each rule reports at most one error, the first it breaks, with the code of the Catalog error catalogue.
/// </summary>
internal static class CategoryRules
{
    /// <summary>Required display name of at most <see cref="Category.NameMaxLength"/> characters.</summary>
    public static IRuleBuilderOptions<T, string> CategoryName<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(Errors.Catalog.NameRequired)
            .MaximumLength(Category.NameMaxLength).WithError(Errors.Catalog.NameTooLong);
    }

    /// <summary>
    /// Required daily rate: greater than 0, at most <see cref="Category.MaxDailyRate"/> PLN, at most 2 decimal places.
    /// </summary>
    public static IRuleBuilderOptions<T, decimal?> DailyRate<T>(this IRuleBuilderInitial<T, decimal?> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotNull().WithError(Errors.Catalog.DailyRateRequired)
            .Must(rate => rate is > 0 and <= Category.MaxDailyRate && HasAtMostTwoDecimalPlaces(rate.Value))
            .WithError(Errors.Catalog.InvalidDailyRate);
    }

    private static bool HasAtMostTwoDecimalPlaces(decimal rate) => decimal.Round(rate, 2) == rate;
}
