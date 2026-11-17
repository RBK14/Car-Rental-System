using ErrorOr;

namespace CarRental.Api.Modules.Reservations.Payments;

/// <summary>
/// Charges a payment towards a reservation. The only replaceable dependency of the payment flow;
/// the MVP adapter is <see cref="SimulatedPaymentGateway"/>.
/// </summary>
internal interface IPaymentGateway
{
    /// <summary>
    /// Charges <paramref name="amount"/> for <paramref name="reservationId"/>. On success the caller
    /// records the payment; on failure it returns <see cref="SharedKernel.Errors.Reservations.PaymentDeclined"/>
    /// (or another mapped error) and must not write a payment row.
    /// </summary>
    Task<ErrorOr<Success>> ChargeAsync(long reservationId, decimal amount, CancellationToken cancellationToken);
}
