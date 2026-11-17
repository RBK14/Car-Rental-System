using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations.Booking;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Payments;

/// <summary>
/// Settles the outstanding balance of the customer's reservation (RB-20, RB-29). At balance 0 returns 200
/// without writing; otherwise charges through <see cref="IPaymentGateway"/> and records the payment under a
/// row lock so concurrent pays produce a single payment.
/// </summary>
internal static class PayReservation
{
    private static readonly DatabaseErrorMap PayErrors = new DatabaseErrorMap()
        .OnConcurrencyConflict(Errors.Reservations.ConcurrentModification);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:long}/pay", HandleAsync)
            .WithName("PayReservation")
            .Produces<ReservationResponse>()
            .ProducesErrors(
                Errors.Reservations.NotFound,
                Errors.Reservations.CannotPay,
                Errors.Reservations.PaymentDeclined,
                Errors.Reservations.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        ClaimsPrincipal principal,
        IPaymentGateway paymentGateway,
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var customerId = principal.GetUserId();

        var paid = await InTransactionAsync(
            dbContext,
            async attemptCancellationToken =>
            {
                // Schema name is interpolated; id/customerId are parameters ({0}/{1}).
                var locked = await dbContext.Database
                    .SqlQueryRaw<long>(
                        $"SELECT id AS \"Value\" FROM {ReservationsSchema.Name}.reservations WHERE id = {{0}} AND customer_id = {{1}} FOR UPDATE",
                        id,
                        customerId)
                    .ToListAsync(attemptCancellationToken);
                if (locked.Count == 0)
                {
                    return Errors.Reservations.NotFound;
                }

                var reservation = await dbContext.Reservations
                    .Include(existing => existing.Payments)
                    .SingleAsync(existing => existing.Id == id, attemptCancellationToken);

                var balance = reservation.Balance;
                if (balance == 0m)
                {
                    return reservation;
                }

                var charged = await paymentGateway.ChargeAsync(id, balance, attemptCancellationToken);
                if (charged.IsError)
                {
                    return charged.Errors;
                }

                var paidNow = reservation.Pay(balance, customerId, timeProvider.GetUtcNow());
                if (paidNow.IsError)
                {
                    return paidNow.Errors;
                }

                var saved = await dbContext.TrySaveChangesAsync(PayErrors, attemptCancellationToken);
                if (saved.IsError)
                {
                    return saved.Errors;
                }

                return reservation;
            },
            cancellationToken);

        return paid.ToResult(reservation => TypedResults.Ok(ReservationQueries.ToResponse(reservation)));
    }

    /// <summary>
    /// Runs <paramref name="attempt"/> in a transaction committed only on success, so a declined charge never
    /// leaves a half-written payment. Every attempt starts from a clean change tracker (execution strategy).
    /// </summary>
    private static Task<ErrorOr<Reservation>> InTransactionAsync(
        AppDbContext dbContext,
        Func<CancellationToken, Task<ErrorOr<Reservation>>> attempt,
        CancellationToken cancellationToken) =>
        dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            async attemptCancellationToken =>
            {
                dbContext.ChangeTracker.Clear();

                await using var transaction = await dbContext.Database.BeginTransactionAsync(attemptCancellationToken);

                var result = await attempt(attemptCancellationToken);
                if (!result.IsError)
                {
                    await transaction.CommitAsync(attemptCancellationToken);
                }

                return result;
            },
            cancellationToken);
}
