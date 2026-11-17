using CarRental.Api.Modules.Catalog.Domain;

using ErrorOr;

namespace CarRental.Api.SharedKernel;

/// <summary>
/// Error catalogue of the Catalog module: category management (name, daily rate) and request validation errors.
/// </summary>
internal static partial class Errors
{
    /// <summary>
    /// Errors of the Catalog module, with codes in the <c>Catalog.&lt;Name&gt;</c> form.
    /// </summary>
    public static class Catalog
    {
        public static readonly Error CategoryNotFound = Error.NotFound(
            "Catalog.CategoryNotFound",
            "Category not found.");

        public static readonly Error CategoryNameTaken = Error.Conflict(
            "Catalog.CategoryNameTaken",
            "A category with this name already exists.");

        public static readonly Error CategoryInUse = Error.Conflict(
            "Catalog.CategoryInUse",
            "The category cannot be deleted because it is used by cars.");

        public static readonly Error NameRequired = Error.Validation(
            "Catalog.NameRequired",
            "Category name is required.");

        public static readonly Error NameTooLong = Error.Validation(
            "Catalog.NameTooLong",
            $"Category name must be at most {Category.NameMaxLength} characters long.");

        public static readonly Error DailyRateRequired = Error.Validation(
            "Catalog.DailyRateRequired",
            "Daily rate is required.");

        public static readonly Error InvalidDailyRate = Error.Validation(
            "Catalog.InvalidDailyRate",
            $"Daily rate must be greater than 0, at most {Category.MaxDailyRate:0} PLN, with at most 2 decimal places.");
    }
}
