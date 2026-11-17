namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Customer reservation booking. Mapped into the customer-only <c>/api/reservations</c> group.
/// </summary>
internal static class ReservationEndpoints
{
    public static RouteGroupBuilder MapReservationEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        CreateReservation.Map(group);

        return group;
    }
}
