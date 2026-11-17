using ErrorOr;

namespace CarRental.Api.Modules.Reservations.Payments;

/// <summary>
/// Always-succeeding payment adapter for the MVP (no real PSP).
/// </summary>
internal sealed class SimulatedPaymentGateway : IPaymentGateway
{
    public Task<ErrorOr<Success>> ChargeAsync(
        long reservationId,
        decimal amount,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(amount, 0);

        return Task.FromResult<ErrorOr<Success>>(Result.Success);
    }
}
