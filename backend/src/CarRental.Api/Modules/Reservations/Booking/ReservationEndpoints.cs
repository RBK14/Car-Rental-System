using CarRental.Api.Modules.Reservations.Payments;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Customer reservation booking and payments. Mapped into the customer-only <c>/api/reservations</c> group.
/// </summary>
internal static class ReservationEndpoints
{
    public static RouteGroupBuilder MapReservationEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        CreateReservation.Map(group);
        ListMyReservations.Map(group);
        GetMyReservationCounts.Map(group);
        GetReservation.Map(group);
        PayReservation.Map(group);
        CancelReservation.Map(group);

        return group;
    }
}
