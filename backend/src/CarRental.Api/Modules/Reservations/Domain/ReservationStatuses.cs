using System.Linq.Expressions;

namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Named sets of <see cref="ReservationStatus"/> values, so no query or rule keeps its own copy of the list.
/// </summary>
internal static class ReservationStatuses
{
    /// <summary>
    /// Statuses that block the car's dates: the same set as the <c>WHERE</c> of <c>ex_reservations_car_period</c>.
    /// </summary>
    public static readonly ReservationStatus[] Active =
    [
        ReservationStatus.PendingPayment,
        ReservationStatus.Confirmed,
        ReservationStatus.CarIssued,
        ReservationStatus.LateReturn,
    ];

    /// <summary>
    /// Statuses before the car is handed over: the reservation can still be cancelled or get another car.
    /// </summary>
    public static readonly ReservationStatus[] BeforeIssue =
    [
        ReservationStatus.PendingPayment,
        ReservationStatus.Confirmed,
    ];

    /// <summary>
    /// Statuses of a rental in progress, with the car at the customer (RB-26).
    /// </summary>
    public static readonly ReservationStatus[] InRental =
    [
        ReservationStatus.CarIssued,
        ReservationStatus.LateReturn,
    ];

    /// <summary>
    /// EF-translatable form of <see cref="Active"/>.
    /// </summary>
    public static readonly Expression<Func<Reservation, bool>> IsActive =
        reservation => Active.Contains(reservation.Status);

    /// <summary>
    /// EF-translatable form of <see cref="BeforeIssue"/>.
    /// </summary>
    public static readonly Expression<Func<Reservation, bool>> IsBeforeIssue =
        reservation => BeforeIssue.Contains(reservation.Status);

    /// <summary>
    /// EF-translatable form of <see cref="InRental"/>.
    /// </summary>
    public static readonly Expression<Func<Reservation, bool>> IsInRental =
        reservation => InRental.Contains(reservation.Status);
}
