using ErrorOr;

namespace CarRental.Api.SharedKernel;

/// <summary>
/// Error catalogue of the Reservations module: booking, payments, staff operations and request validation.
/// </summary>
internal static partial class Errors
{
    /// <summary>
    /// Errors of the Reservations module, with codes in the <c>Reservations.&lt;Name&gt;</c> form.
    /// </summary>
    public static class Reservations
    {
        public static readonly Error Overlap = Error.Conflict(
            "Reservations.Overlap",
            "The car is already reserved in this period.");

        public static readonly Error CarNotFound = Error.NotFound(
            "Reservations.CarNotFound",
            "Car not found.");

        public static readonly Error CarUnavailable = Error.Conflict(
            "Reservations.CarUnavailable",
            "The car is not available for reservation.");

        public static readonly Error StartInPast = Error.Validation(
            "Reservations.StartInPast",
            "The rental start must not be in the past.");

        public static readonly Error InvalidEndAt = Error.Validation(
            "Reservations.InvalidEndAt",
            "The rental end must be later than the start.");

        public static readonly Error TermsNotAccepted = Error.Validation(
            "Reservations.TermsNotAccepted",
            "The terms of service must be accepted.");

        public static readonly Error CarIdRequired = Error.Validation(
            "Reservations.CarIdRequired",
            "Car id is required.");

        public static readonly Error StartAtRequired = Error.Validation(
            "Reservations.StartAtRequired",
            "Rental start is required.");

        public static readonly Error EndAtRequired = Error.Validation(
            "Reservations.EndAtRequired",
            "Rental end is required.");
    }
}
