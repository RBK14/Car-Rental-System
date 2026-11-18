using System.Linq.Expressions;

namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Shared predicate for an active rental that blocks issue and car replacement (RB-26, RB-27):
/// <see cref="ReservationStatus.LateReturn"/>, or <see cref="ReservationStatus.CarIssued"/> past its planned end.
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
