namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Staff conflict list. Mapped into the staff-only <c>/api/staff/conflicts</c> group.
/// </summary>
internal static class ReservationConflictEndpoints
{
    public static RouteGroupBuilder MapReservationConflictEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListReservationConflicts.Map(group);

        return group;
    }
}
