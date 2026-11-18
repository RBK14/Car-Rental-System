namespace CarRental.Api.Modules.Reservations.Dashboard;

/// <summary>
/// Staff dashboard. Mapped into the staff-only <c>/api/staff/dashboard</c> group.
/// </summary>
internal static class StaffDashboardEndpoints
{
    public static RouteGroupBuilder MapStaffDashboardEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        GetStaffDashboard.Map(group);

        return group;
    }
}
