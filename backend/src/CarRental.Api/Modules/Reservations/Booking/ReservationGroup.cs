using System.Linq.Expressions;

using CarRental.Api.Modules.Reservations.Domain;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Tabs of the customer's reservation list ("Moje rezerwacje"). Every reservation status belongs to exactly one group.
/// </summary>
internal enum ReservationGroup
{
    /// <summary>Not finished yet: pending payment, confirmed, car issued or late return.</summary>
    Active,

    /// <summary>Finished: completed or no-show.</summary>
    History,

    /// <summary>Cancelled before the car was issued.</summary>
    Cancelled,
}

/// <summary>
/// Statuses in each <see cref="ReservationGroup"/>.
/// </summary>
internal static class ReservationGroups
{
    private static readonly ReservationStatus[] History = [ReservationStatus.Completed, ReservationStatus.NoShow];

    private static readonly ReservationStatus[] Cancelled = [ReservationStatus.Cancelled];

    /// <summary>
    /// The statuses of the group. Active is <see cref="ReservationStatuses.Active"/>, the set that blocks the car's dates.
    /// </summary>
    public static IReadOnlyList<ReservationStatus> StatusesOf(ReservationGroup group) => group switch
    {
        ReservationGroup.Active => ReservationStatuses.Active,
        ReservationGroup.History => History,
        ReservationGroup.Cancelled => Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown reservation group."),
    };

    /// <summary>The group of a status.</summary>
    public static ReservationGroup Of(ReservationStatus status) =>
        Enum.GetValues<ReservationGroup>().Single(group => StatusesOf(group).Contains(status));

    /// <summary>EF-translatable filter: the reservation is in the group.</summary>
    public static Expression<Func<Reservation, bool>> IsIn(ReservationGroup group)
    {
        var statuses = StatusesOf(group).ToArray();
        return reservation => statuses.Contains(reservation.Status);
    }
}
