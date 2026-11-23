using System.Linq.Expressions;

namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Shared predicate for a blocking rental (RB-27): <see cref="ReservationStatus.LateReturn"/>, or
/// <see cref="ReservationStatus.CarIssued"/> past its planned end even when staff have not marked it late yet.
/// It blocks new reservations, car replacement and later reservations of the same car (conflicts).
/// Issuing a car is stricter (RB-26): any rental in progress (<see cref="ReservationStatuses.InRental"/>) blocks it.
/// </summary>
internal static class BlockingRentals
{
    /// <summary>
    /// Expression usable in EF queries: the reservation blocks its car at <paramref name="now"/>.
    /// </summary>
    public static Expression<Func<Reservation, bool>> BlocksCar(DateTimeOffset now)
    {
        var nowUtc = now.ToUniversalTime();
        return reservation =>
            reservation.Status == ReservationStatus.LateReturn
            || (reservation.Status == ReservationStatus.CarIssued && reservation.EndAt <= nowUtc);
    }
}
