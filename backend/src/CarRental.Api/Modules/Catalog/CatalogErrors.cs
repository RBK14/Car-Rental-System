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

        public static readonly Error CarNotFound = Error.NotFound(
            "Catalog.CarNotFound",
            "Car not found.");

        /// <summary>
        /// RB-02: the return date and time must be later than the pickup date and time.
        /// </summary>
        public static readonly Error InvalidDateRange = Error.Validation(
            "Catalog.InvalidDateRange",
            "The return date and time must be later than the pickup date and time.");

        public static readonly Error CategoryIdRequired = Error.Validation(
            "Catalog.CategoryIdRequired",
            "Category id is required and must be greater than 0.");

        public static readonly Error InvalidPriceMin = Error.Validation(
            "Catalog.InvalidPriceMin",
            "The minimum price must be greater than 0.");

        public static readonly Error InvalidPriceRange = Error.Validation(
            "Catalog.InvalidPriceRange",
            "The minimum price must not be greater than the maximum price.");

        public static readonly Error InvalidPriceMax = Error.Validation(
            "Catalog.InvalidPriceMax",
            "The maximum price must be greater than 0.");

        public static readonly Error InvalidSeats = Error.Validation(
            "Catalog.InvalidSeats",
            "The number of seats must be greater than 0.");

        public static readonly Error InvalidTransmission = Error.Validation(
            "Catalog.InvalidTransmission",
            "Unknown transmission.");

        public static readonly Error InvalidDrivetrain = Error.Validation(
            "Catalog.InvalidDrivetrain",
            "Unknown drivetrain.");

        public static readonly Error InvalidFuelType = Error.Validation(
            "Catalog.InvalidFuelType",
            "Unknown fuel type.");
    }
}
