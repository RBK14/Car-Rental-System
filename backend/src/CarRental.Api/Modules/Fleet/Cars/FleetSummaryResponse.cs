namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Tiles of the fleet list: the number of cars in each current status. Retired cars are not counted. The tiles "in
/// rental" and "unavailable" are <c>rented + lateReturn</c> and <c>unavailable</c> (of which <c>inService</c>).
/// The numbers are the same as <c>fleet</c> of the staff dashboard.
/// </summary>
/// <param name="Total">All cars that are not retired; the sum of the five statuses.</param>
/// <param name="Available">In the yard, free today.</param>
/// <param name="Reserved">In the yard, with a reservation in progress or starting today.</param>
/// <param name="Rented">At a customer, return in the future.</param>
/// <param name="LateReturn">At a customer, past the planned return.</param>
/// <param name="Unavailable">Marked unavailable by staff and not at a customer.</param>
/// <param name="InService">Unavailable cars with the reason "Service" (a part of <paramref name="Unavailable"/>).</param>
internal sealed record FleetSummaryResponse(
    int Total,
    int Available,
    int Reserved,
    int Rented,
    int LateReturn,
    int Unavailable,
    int InService)
{
    public static FleetSummaryResponse From(FleetSummary summary) => new(
        summary.Total,
        summary.Available,
        summary.Reserved,
        summary.Rented,
        summary.LateReturn,
        summary.Unavailable,
        summary.InService);
}
