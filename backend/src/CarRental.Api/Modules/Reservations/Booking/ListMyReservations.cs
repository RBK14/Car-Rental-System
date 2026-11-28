using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Paged list of the signed-in customer's reservations, optionally filtered by status and by tab (status group).
/// </summary>
internal static class ListMyReservations
{
    /// <summary>
    /// Sort fields of the customer's reservation list. By default newest start first; the id keeps the order stable.
    /// </summary>
    private static readonly SortMap<ReservationQueries.ReservationRow> ReservationSorts =
        new SortMap<ReservationQueries.ReservationRow>(reservation => reservation.Id)
            .Add("startAt", reservation => reservation.StartAt)
            .Add("endAt", reservation => reservation.EndAt)
            .Add("createdAt", reservation => reservation.CreatedAt)
            .Add("number", reservation => reservation.Number)
            .Add("totalPrice", reservation => reservation.TotalPrice)
            .Default("-startAt");

    /// <summary>Sort fields of the list, for <see cref="ListMyReservationsQueryValidator"/>.</summary>
    public static ISortFields Sorts => ReservationSorts;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/mine", HandleAsync)
            .WithName("ListMyReservations")
            .WithValidation<ListMyReservationsQuery>()
            .Produces<PagedResult<ReservationResponse>>();

    private static async Task<Ok<PagedResult<ReservationResponse>>> HandleAsync(
        [AsParameters] ListMyReservationsQuery query,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var customerId = principal.GetUserId();
        var reservations = dbContext.Reservations.AsNoTracking()
            .Where(reservation => reservation.CustomerId == customerId);

        if (query.Status is { } status)
        {
            reservations = reservations.Where(reservation => reservation.Status == status);
        }

        if (query.Group is { } group)
        {
            reservations = reservations.Where(ReservationGroups.IsIn(group));
        }

        var page = await ReservationQueries.ToRows(reservations)
            .ToPagedAsync(query, ReservationSorts, cancellationToken);

        return TypedResults.Ok(page.Map(row => row.ToResponse()));
    }
}
