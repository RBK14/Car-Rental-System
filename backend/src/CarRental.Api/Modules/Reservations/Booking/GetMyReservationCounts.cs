using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel.Http;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Numbers for the tabs of the signed-in customer's reservation list: active, history and cancelled.
/// </summary>
internal static class GetMyReservationCounts
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/mine/counts", HandleAsync)
            .WithName("GetMyReservationCounts");

    private static async Task<Ok<ReservationGroupCounts>> HandleAsync(
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var customerId = principal.GetUserId();

        // One query grouped by status; the statuses are then added up into the tabs.
        var byStatus = await dbContext.Reservations.AsNoTracking()
            .Where(reservation => reservation.CustomerId == customerId)
            .GroupBy(reservation => reservation.Status)
            .Select(statusGroup => new { Status = statusGroup.Key, Count = statusGroup.Count() })
            .ToListAsync(cancellationToken);

        int CountOf(ReservationGroup group) =>
            byStatus.Where(row => ReservationGroups.Of(row.Status) == group).Sum(row => row.Count);

        return TypedResults.Ok(new ReservationGroupCounts(
            CountOf(ReservationGroup.Active),
            CountOf(ReservationGroup.History),
            CountOf(ReservationGroup.Cancelled)));
    }
}
