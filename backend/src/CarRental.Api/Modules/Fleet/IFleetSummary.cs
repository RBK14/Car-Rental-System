namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// Public interface of the Fleet module for the number of cars in each current status. The fleet list tiles and the
/// staff dashboard use it, so they always show the same numbers.
/// </summary>
internal interface IFleetSummary
{
    /// <summary>
    /// Counts the cars that are not retired by their current status (<see cref="FleetCarStatuses.Resolve"/>), as of
    /// now. "Today" for reservations is the business day (<c>BusinessCalendar</c>).
    /// </summary>
    Task<FleetSummary> GetAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Number of cars in each current status. Retired cars are not counted.
/// </summary>
/// <param name="Total">All cars that are not retired; the sum of the five statuses.</param>
/// <param name="Available">In the yard, free today.</param>
/// <param name="Reserved">In the yard, with a reservation in progress or starting today.</param>
/// <param name="Rented">At a customer, return in the future.</param>
/// <param name="LateReturn">At a customer, past the planned return.</param>
/// <param name="Unavailable">Marked unavailable by staff and not at a customer.</param>
/// <param name="InService">
/// The part of <paramref name="Unavailable"/> with the reason <see cref="CarUnavailableReasons.Service"/>.
/// </param>
internal sealed record FleetSummary(
    int Total,
    int Available,
    int Reserved,
    int Rented,
    int LateReturn,
    int Unavailable,
    int InService);
