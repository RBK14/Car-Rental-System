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

        public static readonly Error NotFound = Error.NotFound(
            "Reservations.NotFound",
            "Reservation not found.");

        public static readonly Error CannotCancel = Error.Conflict(
            "Reservations.CannotCancel",
            "The reservation can only be cancelled before the car is issued.");

        public static readonly Error CannotPay = Error.Conflict(
            "Reservations.CannotPay",
            "The reservation cannot accept a payment in its current status.");

        public static readonly Error PaymentDeclined = Error.Conflict(
            "Reservations.PaymentDeclined",
            "The payment was declined.");

        public static readonly Error ConcurrentModification = Error.Conflict(
            "Reservations.ConcurrentModification",
            "The reservation was modified by another request. Reload and try again.");

        public static readonly Error InvalidStatus = Error.Validation(
            "Reservations.InvalidStatus",
            "Status is not a valid reservation status.");
    }
}
