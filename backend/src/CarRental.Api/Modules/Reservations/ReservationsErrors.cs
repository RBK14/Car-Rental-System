using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Persistence;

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

        public static readonly Error InvalidGroup = Error.Validation(
            "Reservations.InvalidGroup",
            "Group must be Active, History or Cancelled.");

        public static readonly Error CannotIssue = Error.Conflict(
            "Reservations.CannotIssue",
            "The car can only be issued for a confirmed reservation.");

        public static readonly Error CannotReturn = Error.Conflict(
            "Reservations.CannotReturn",
            "The car can only be returned from an active rental.");

        public static readonly Error CannotMarkLate = Error.Conflict(
            "Reservations.CannotMarkLate",
            "A late return can only be marked while the car is issued.");

        public static readonly Error ReturnNotYetDue = Error.Conflict(
            "Reservations.ReturnNotYetDue",
            "A late return can only be marked after the planned return time.");

        public static readonly Error CannotMarkNoShow = Error.Conflict(
            "Reservations.CannotMarkNoShow",
            "A no-show can only be marked for a confirmed reservation.");

        public static readonly Error NoShowTooEarly = Error.Conflict(
            "Reservations.NoShowTooEarly",
            "A no-show can be marked at the earliest one hour after the planned start.");

        public static readonly Error CarStillRented = Error.Conflict(
            "Reservations.CarStillRented",
            "The car has an active rental that blocks it.");

        public static readonly Error InvalidIssueMileage = Error.Conflict(
            "Reservations.InvalidIssueMileage",
            "Issue mileage must be greater than or equal to the car's recorded mileage.");

        public static readonly Error InvalidReturnMileage = Error.Conflict(
            "Reservations.InvalidReturnMileage",
            "Return mileage must be greater than or equal to the issue mileage.");

        public static readonly Error MileageRequired = Error.Validation(
            "Reservations.MileageRequired",
            "Mileage is required.");

        public static readonly Error InvalidMileage = Error.Validation(
            "Reservations.InvalidMileage",
            "Mileage must be 0 or greater.");

        public static readonly Error EnergyLevelRequired = Error.Validation(
            "Reservations.EnergyLevelRequired",
            "Fuel or battery level is required.");

        public static readonly Error InvalidEnergyLevel = Error.Validation(
            "Reservations.InvalidEnergyLevel",
            $"Fuel or battery level must be between {HandoverProtocol.MinEnergyLevel} and {HandoverProtocol.MaxEnergyLevel}.");

        public static readonly Error NoteTooLong = Error.Validation(
            "Reservations.NoteTooLong",
            "Note must be at most 1000 characters long.");

        public static readonly Error NotesTooLong = Error.Validation(
            "Reservations.NotesTooLong",
            "Notes must be at most 1000 characters long.");

        public static readonly Error SearchTooLong = Error.Validation(
            "Reservations.SearchTooLong",
            $"Search phrase must be at most {LikePattern.SearchMaxLength} characters long.");

        public static readonly Error InvalidDateRange = Error.Validation(
            "Reservations.InvalidDateRange",
            "The filter end must be later than the filter start.");

        public static readonly Error InvalidLimit = Error.Validation(
            "Reservations.InvalidLimit",
            "Limit must be between 1 and 50.");

        public static readonly Error CannotReplaceCar = Error.Conflict(
            "Reservations.CannotReplaceCar",
            "The car can only be replaced before it is issued.");

        public static readonly Error InvalidReplacementCar = Error.Conflict(
            "Reservations.InvalidReplacementCar",
            "The replacement car must be different and of the same category and transmission.");

        public static readonly Error CannotExtendTerm = Error.Conflict(
            "Reservations.CannotExtendTerm",
            "The term can only be extended while the return is late.");

        public static readonly Error TermShorteningNotAllowed = Error.Conflict(
            "Reservations.TermShorteningNotAllowed",
            "The rental end can only be extended, not shortened.");

        public static readonly Error ExtendedEndInPast = Error.Conflict(
            "Reservations.ExtendedEndInPast",
            "The new rental end must be later than the current time.");

        public static readonly Error InvalidPenaltyAmount = Error.Validation(
            "Reservations.InvalidPenaltyAmount",
            $"Penalty amount must be greater than 0, at most {Reservation.MaxPenaltyAmount:0} PLN, with at most 2 decimal places.");

        public static readonly Error PenaltyReasonRequired = Error.Validation(
            "Reservations.PenaltyReasonRequired",
            "Penalty reason is required when a penalty amount is set.");

        public static readonly Error PenaltyAmountRequired = Error.Validation(
            "Reservations.PenaltyAmountRequired",
            "Penalty amount is required when a penalty reason is set.");

        public static readonly Error PenaltyReasonTooLong = Error.Validation(
            "Reservations.PenaltyReasonTooLong",
            "Penalty reason must be at most 500 characters long.");
    }
}
