using CarRental.Api.Modules.Reservations.Handover;
using CarRental.Api.Modules.Reservations.Replacement;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Staff reservation management and handover. Mapped into the staff-only <c>/api/staff/reservations</c> group.
/// </summary>
internal static class StaffReservationEndpoints
{
    public static RouteGroupBuilder MapStaffReservationEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListStaffReservations.Map(group);
        CountStaffReservations.Map(group);
        GetStaffReservation.Map(group);
        UpdateReservationNotes.Map(group);
        CancelStaffReservation.Map(group);
        IssueCar.Map(group);
        ReturnCar.Map(group);
        MarkReservationLate.Map(group);
        MarkReservationNoShow.Map(group);
        ListReplacementCars.Map(group);
        ReplaceReservationCar.Map(group);
        ExtendReservationTerm.Map(group);

        return group;
    }
}
