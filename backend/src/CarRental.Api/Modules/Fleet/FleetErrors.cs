using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Persistence;
using CarRental.Api.SharedKernel.Persistence;

using ErrorOr;

namespace CarRental.Api.SharedKernel;

/// <summary>
/// Error catalogue of the Fleet module: car management (registration numbers, dictionaries, status changes, photos)
/// and request validation errors.
/// </summary>
internal static partial class Errors
{
    /// <summary>
    /// Errors of the Fleet module, with codes in the <c>Fleet.&lt;Name&gt;</c> form.
    /// </summary>
    public static class Fleet
    {
        public static readonly Error CarNotFound = Error.NotFound(
            "Fleet.CarNotFound",
            "Car not found.");

        public static readonly Error DuplicateRegistration = Error.Conflict(
            "Fleet.DuplicateRegistration",
            "A car with this registration number already exists.");

        public static readonly Error ConcurrentModification = Error.Conflict(
            "Fleet.ConcurrentModification",
            "The car was changed by someone else at the same time. Reload it and try again.");

        public static readonly Error CarHasReservations = Error.Conflict(
            "Fleet.CarHasReservations",
            "The category and transmission of a car that has reservations cannot be changed.");

        public static readonly Error RegistrationNumberRequired = Error.Validation(
            "Fleet.RegistrationNumberRequired",
            "Registration number is required.");

        public static readonly Error RegistrationNumberTooLong = Error.Validation(
            "Fleet.RegistrationNumberTooLong",
            $"Registration number must be at most {CarConfiguration.RegistrationNumberMaxLength} characters long.");

        public static readonly Error MakeNotFound = Error.NotFound(
            "Fleet.MakeNotFound",
            "Make not found.");

        public static readonly Error ModelNotFound = Error.NotFound(
            "Fleet.ModelNotFound",
            "Model not found.");

        public static readonly Error EquipmentNotFound = Error.NotFound(
            "Fleet.EquipmentNotFound",
            "Equipment not found.");

        public static readonly Error MakeNameTaken = Error.Conflict(
            "Fleet.MakeNameTaken",
            "A make with this name already exists.");

        public static readonly Error ModelNameTaken = Error.Conflict(
            "Fleet.ModelNameTaken",
            "A model with this name already exists for this make.");

        public static readonly Error EquipmentNameTaken = Error.Conflict(
            "Fleet.EquipmentNameTaken",
            "An equipment item with this name already exists.");

        public static readonly Error DictionaryItemInUse = Error.Conflict(
            "Fleet.DictionaryItemInUse",
            "The item cannot be deleted because it is in use.");

        public static readonly Error UnknownMake = Error.Validation(
            "Fleet.UnknownMake",
            "The make does not exist.");

        public static readonly Error MakeRequired = Error.Validation(
            "Fleet.MakeRequired",
            "Make is required.");

        public static readonly Error DictionaryNameRequired = Error.Validation(
            "Fleet.DictionaryNameRequired",
            "Name is required.");

        public static readonly Error DictionaryNameTooLong = Error.Validation(
            "Fleet.DictionaryNameTooLong",
            $"Name must be at most {Make.NameMaxLength} characters long.");

        public static readonly Error UnknownModel = Error.Validation(
            "Fleet.UnknownModel",
            "The model does not exist.");

        public static readonly Error UnknownCategory = Error.Validation(
            "Fleet.UnknownCategory",
            "The category does not exist.");

        public static readonly Error UnknownEquipment = Error.Validation(
            "Fleet.UnknownEquipment",
            "At least one of the equipment items does not exist.");

        public static readonly Error InvalidTransmission = Error.Validation(
            "Fleet.InvalidTransmission",
            "Transmission is not valid.");

        public static readonly Error InvalidDrivetrain = Error.Validation(
            "Fleet.InvalidDrivetrain",
            "Drivetrain is not valid.");

        public static readonly Error InvalidFuelType = Error.Validation(
            "Fleet.InvalidFuelType",
            "Fuel type is not valid.");

        public static readonly Error SeatsOutOfRange = Error.Validation(
            "Fleet.SeatsOutOfRange",
            $"Number of seats must be between {Car.MinSeats} and {Car.MaxSeats}.");

        public static readonly Error InvalidMileage = Error.Validation(
            "Fleet.InvalidMileage",
            "Mileage must be 0 or greater.");

        public static readonly Error InvalidStatus = Error.Validation(
            "Fleet.InvalidStatus",
            $"Status must be {CarStatus.Available}, {CarStatus.Unavailable} or {CarStatus.Retired}.");

        public static readonly Error UnavailableReasonRequired = Error.Validation(
            "Fleet.UnavailableReasonRequired",
            "A reason is required when the car is made unavailable.");

        public static readonly Error UnavailableReasonTooLong = Error.Validation(
            "Fleet.UnavailableReasonTooLong",
            $"Reason must be at most {CarConfiguration.UnavailableReasonMaxLength} characters long.");

        public static readonly Error PhotoRequired = Error.Validation(
            "Fleet.PhotoRequired",
            "A photo file is required.");

        public static readonly Error UnsupportedPhotoType = Error.Validation(
            "Fleet.UnsupportedPhotoType",
            "The photo must be a JPEG, PNG or WebP image.");

        public static readonly Error PhotoTooLarge = Error.Validation(
            "Fleet.PhotoTooLarge",
            "The photo file is too large.");

        public static readonly Error SearchTooLong = Error.Validation(
            "Fleet.SearchTooLong",
            $"Search phrase must be at most {LikePattern.SearchMaxLength} characters long.");
    }
}
