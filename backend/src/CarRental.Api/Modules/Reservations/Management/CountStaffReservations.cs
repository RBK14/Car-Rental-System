using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Reservation counts by status for staff tabs and the sidebar (Rezerwacje, Wydania, Zwroty).
/// </summary>
internal static class CountStaffReservations
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/counts", HandleAsync)
            .WithName("CountStaffReservations")
            .WithValidation<CountStaffReservationsQuery>()
            .Produces<StaffReservationCounts>();

    private static async Task<Ok<StaffReservationCounts>> HandleAsync(
        [AsParameters] CountStaffReservationsQuery query,
        AppDbContext dbContext,
        ICustomerDirectory customers,
        CancellationToken cancellationToken)
    {
        var reservations = StaffReservationFilters.Apply(
            dbContext.Reservations.AsNoTracking(),
            customers,
            query.Search,
            query.From,
            query.To);

        var byStatus = await reservations
            .GroupBy(reservation => reservation.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);

        int CountOf(ReservationStatus status) =>
            byStatus.TryGetValue(status, out var count) ? count : 0;

        var pendingPayment = CountOf(ReservationStatus.PendingPayment);
        var confirmed = CountOf(ReservationStatus.Confirmed);
        var carIssued = CountOf(ReservationStatus.CarIssued);
        var lateReturn = CountOf(ReservationStatus.LateReturn);
        var completed = CountOf(ReservationStatus.Completed);
        var cancelled = CountOf(ReservationStatus.Cancelled);
        var noShow = CountOf(ReservationStatus.NoShow);

        return TypedResults.Ok(new StaffReservationCounts(
            All: pendingPayment + confirmed + carIssued + lateReturn + completed + cancelled + noShow,
            PendingPayment: pendingPayment,
            Confirmed: confirmed,
            CarIssued: carIssued,
            LateReturn: lateReturn,
            Completed: completed,
            Cancelled: cancelled,
            NoShow: noShow,
            ToIssue: confirmed,
            ToReturn: carIssued + lateReturn));
    }
}

/// <summary>
/// Staff reservation counters for tabs and the sidebar.
/// </summary>
/// <param name="All">Every status combined.</param>
/// <param name="PendingPayment">Awaiting payment.</param>
/// <param name="Confirmed">Confirmed (paid).</param>
/// <param name="CarIssued">Car handed over.</param>
/// <param name="LateReturn">Late return.</param>
/// <param name="Completed">Completed rentals.</param>
/// <param name="Cancelled">Cancelled reservations.</param>
/// <param name="NoShow">No-shows.</param>
/// <param name="ToIssue">Confirmed reservations waiting for issue (Wydania).</param>
/// <param name="ToReturn">Active rentals waiting for return (Zwroty).</param>
internal sealed record StaffReservationCounts(
    int All,
    int PendingPayment,
    int Confirmed,
    int CarIssued,
    int LateReturn,
    int Completed,
    int Cancelled,
    int NoShow,
    int ToIssue,
    int ToReturn);
