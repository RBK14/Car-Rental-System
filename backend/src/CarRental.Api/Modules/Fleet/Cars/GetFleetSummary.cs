using Microsoft.AspNetCore.Http.HttpResults;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Tiles of the fleet list: all, available, in rental and unavailable cars (with the number in service).
/// </summary>
internal static class GetFleetSummary
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/summary", HandleAsync)
            .WithName("GetFleetSummary");

    private static async Task<Ok<FleetSummaryResponse>> HandleAsync(
        IFleetSummary fleetSummary,
        CancellationToken cancellationToken)
    {
        var summary = await fleetSummary.GetAsync(cancellationToken);

        return TypedResults.Ok(FleetSummaryResponse.From(summary));
    }
}
