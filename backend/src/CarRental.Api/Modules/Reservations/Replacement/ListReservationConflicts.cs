using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Lists pending and confirmed reservations whose car is blocked by a late or overdue rental (RB-27).
/// </summary>
internal static class ListReservationConflicts
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("ListReservationConflicts")
            .Produces<IReadOnlyList<ReservationConflictItem>>();

    private static async Task<Ok<IReadOnlyList<ReservationConflictItem>>> HandleAsync(
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var items = await ReservationConflictQueries.ListAsync(
            dbContext, cars, customers, timeProvider.GetUtcNow(), cancellationToken);
        return TypedResults.Ok(items);
    }
}
