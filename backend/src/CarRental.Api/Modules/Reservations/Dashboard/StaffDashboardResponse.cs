using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.Modules.Reservations.Replacement;

namespace CarRental.Api.Modules.Reservations.Dashboard;

/// <summary>
/// Staff dashboard: today's pickups and returns, active rentals, fleet snapshot and attention lists.
/// </summary>
internal sealed record StaffDashboardResponse(
    StaffDashboardSection Pickups,
    StaffDashboardSection Returns,
    StaffDashboardSection ActiveRentals,
    StaffDashboardFleet Fleet,
    StaffDashboardAttention Attention);

/// <summary>
/// A dashboard section with a total count and a short list of items.
/// </summary>
internal sealed record StaffDashboardSection(
    int Count,
    IReadOnlyList<StaffReservationListItem> Items);

/// <summary>
/// Fleet snapshot for the dashboard. Each non-retired car is in exactly one bucket.
/// </summary>
/// <param name="Total">Sum of the status buckets (excludes retired cars).</param>
/// <param name="Available">Stored Available and no derived rental status.</param>
/// <param name="Reserved">Derived reserved.</param>
/// <param name="Rented">Derived rented.</param>
/// <param name="LateReturn">Derived late return.</param>
/// <param name="Unavailable">Stored Unavailable (includes those in service).</param>
/// <param name="InService">Unavailable with reason "Service".</param>
internal sealed record StaffDashboardFleet(
    int Total,
    int Available,
    int Reserved,
    int Rented,
    int LateReturn,
    int Unavailable,
    int InService);

/// <summary>
/// Attention lists: late returns, conflicts, pending payments and outstanding balances (RB-27, RB-30).
/// </summary>
internal sealed record StaffDashboardAttention(
    StaffDashboardSection LateReturns,
    StaffDashboardConflictSection Conflicts,
    StaffDashboardSection PendingPayments,
    StaffDashboardSection OutstandingBalances);

/// <summary>
/// Conflict section with <see cref="ReservationConflictItem"/> rows.
/// </summary>
internal sealed record StaffDashboardConflictSection(
    int Count,
    IReadOnlyList<ReservationConflictItem> Items);
