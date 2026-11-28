using System.Linq.Expressions;

namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// EF-translatable balance rules (RB-29, RB-30), so the staff dashboard and the customer debt cannot disagree.
/// </summary>
internal static class ReservationBalances
{
    /// <summary>
    /// Statuses in which a positive balance is money the customer owes: the car was issued (RB-30 allows completing
    /// with a balance). A pending or cancelled reservation is not a debt, although its balance is the unpaid price,
    /// because nothing is charged without the customer's payment (RB-23, RB-24).
    /// </summary>
    public static readonly ReservationStatus[] Owing =
    [
        ReservationStatus.CarIssued,
        ReservationStatus.LateReturn,
        ReservationStatus.Completed,
    ];

    /// <summary>
    /// Balance of a reservation: total price + penalties − payments (<see cref="Reservation.Balance"/> in SQL).
    /// </summary>
    public static readonly Expression<Func<Reservation, decimal>> Balance =
        reservation => reservation.TotalPrice
            + reservation.PenaltyAmount
            - (reservation.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m);

    /// <summary>
    /// The reservation is an outstanding debt: a status in <see cref="Owing"/> and a positive <see cref="Balance"/>.
    /// </summary>
    public static readonly Expression<Func<Reservation, bool>> IsOutstanding =
        reservation => Owing.Contains(reservation.Status)
            && reservation.TotalPrice
                + reservation.PenaltyAmount
                - (reservation.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m) > 0m;

    /// <summary>
    /// Sum of the outstanding balances of each customer of <paramref name="reservations"/>; customers without debt are
    /// left out.
    /// </summary>
    public static IQueryable<CustomerDebt> OutstandingByCustomer(IQueryable<Reservation> reservations) =>
        reservations
            .Where(IsOutstanding)
            .Select(reservation => new
            {
                reservation.CustomerId,
                Balance = reservation.TotalPrice
                    + reservation.PenaltyAmount
                    - (reservation.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m),
            })
            .GroupBy(row => row.CustomerId)
            .Select(customer => new CustomerDebt(customer.Key, customer.Sum(row => row.Balance)));
}

/// <summary>
/// The outstanding balance of a customer.
/// </summary>
/// <param name="CustomerId">Customer id.</param>
/// <param name="Amount">Sum of the positive balances of the customer's issued and completed reservations, in PLN.</param>
internal sealed record CustomerDebt(long CustomerId, decimal Amount);
