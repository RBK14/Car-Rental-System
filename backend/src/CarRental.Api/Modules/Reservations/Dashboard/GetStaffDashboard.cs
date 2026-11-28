using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Handover;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.Modules.Reservations.Replacement;
using CarRental.Api.SharedKernel.Time;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Dashboard;

/// <summary>
/// Staff dashboard: today's pickups and returns, active rentals, fleet snapshot and attention lists.
/// </summary>
internal static class GetStaffDashboard
{
    public const int DefaultLimit = 10;

    public const int MinLimit = 1;

    public const int MaxLimit = 50;

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("GetStaffDashboard")
            .WithValidation<GetStaffDashboardQuery>()
            .Produces<StaffDashboardResponse>();

    private static async Task<Ok<StaffDashboardResponse>> HandleAsync(
        [AsParameters] GetStaffDashboardQuery query,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        IFleetSummary fleetSummary,
        BusinessCalendar calendar,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var limit = query.Limit;
        var now = timeProvider.GetUtcNow().ToUniversalTime();
        var (from, to) = calendar.GetDay(now);
        var blocksCar = BlockingRentals.BlocksCar(now);

        var pickupsQuery = dbContext.Reservations.AsNoTracking()
            .Where(ReservationStatuses.IsBeforeIssue)
            .Where(reservation => reservation.StartAt >= from && reservation.StartAt < to);

        var returnsQuery = dbContext.Reservations.AsNoTracking()
            .Where(ReservationStatuses.IsInRental)
            .Where(reservation => reservation.EndAt >= from && reservation.EndAt < to);

        var activeRentalsQuery = dbContext.Reservations.AsNoTracking()
            .Where(ReservationStatuses.IsInRental);

        var lateReturnsQuery = dbContext.Reservations.AsNoTracking().Where(blocksCar);

        var pendingPaymentsQuery = dbContext.Reservations.AsNoTracking()
            .Where(reservation => reservation.Status == ReservationStatus.PendingPayment);

        var outstandingBalancesQuery = dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                (ReservationStatuses.InRental.Contains(reservation.Status)
                    || reservation.Status == ReservationStatus.Completed)
                && reservation.TotalPrice + reservation.PenaltyAmount
                    - (reservation.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m) > 0m);

        var pickups = await LoadSectionAsync(
            pickupsQuery.OrderBy(reservation => reservation.StartAt),
            cars, customers, limit, cancellationToken);
        var returns = await LoadSectionAsync(
            returnsQuery.OrderBy(reservation => reservation.EndAt),
            cars, customers, limit, cancellationToken);
        var activeRentals = await LoadSectionAsync(
            activeRentalsQuery.OrderBy(reservation => reservation.EndAt),
            cars, customers, limit, cancellationToken);
        var lateReturns = await LoadSectionAsync(
            lateReturnsQuery.OrderBy(reservation => reservation.EndAt),
            cars, customers, limit, cancellationToken);
        var pendingPayments = await LoadSectionAsync(
            pendingPaymentsQuery.OrderBy(reservation => reservation.StartAt),
            cars, customers, limit, cancellationToken);
        var outstandingBalances = await LoadSectionAsync(
            outstandingBalancesQuery.OrderByDescending(reservation =>
                reservation.TotalPrice + reservation.PenaltyAmount
                - (reservation.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m)),
            cars, customers, limit, cancellationToken);

        var conflicts = await ReservationConflictQueries.ListWithCountAsync(
            dbContext, cars, customers, now, limit, cancellationToken);

        var fleet = await BuildFleetAsync(fleetSummary, cancellationToken);

        return TypedResults.Ok(new StaffDashboardResponse(
            pickups,
            returns,
            activeRentals,
            fleet,
            new StaffDashboardAttention(
                lateReturns,
                new StaffDashboardConflictSection(conflicts.Count, conflicts.Items),
                pendingPayments,
                outstandingBalances)));
    }

    private static async Task<StaffDashboardSection> LoadSectionAsync(
        IOrderedQueryable<Reservation> ordered,
        ICarCatalog cars,
        ICustomerDirectory customers,
        int limit,
        CancellationToken cancellationToken)
    {
        var count = await ordered.CountAsync(cancellationToken);
        var rows = await StaffReservationQueries.ToRows(ordered.Take(limit), cars.Cars)
            .ToListAsync(cancellationToken);

        var contacts = (await customers.ListAsync(
                rows.Select(row => row.CustomerId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(contact => contact.Id);

        IReadOnlyList<StaffReservationListItem> items = rows.Select(row =>
        {
            var customer = contacts.TryGetValue(row.CustomerId, out var contact)
                ? StaffReservationQueries.ToCustomer(contact)
                : new StaffReservationCustomer(row.CustomerId, string.Empty, string.Empty, string.Empty, null);
            return row.ToListItem(customer);
        }).ToList();

        return new StaffDashboardSection(count, items);
    }

    // Fleet counts come from the Fleet module, so the dashboard and the fleet list tiles always agree.
    private static async Task<StaffDashboardFleet> BuildFleetAsync(
        IFleetSummary fleetSummary,
        CancellationToken cancellationToken)
    {
        var summary = await fleetSummary.GetAsync(cancellationToken);

        return new StaffDashboardFleet(
            Total: summary.Total,
            Available: summary.Available,
            Reserved: summary.Reserved,
            Rented: summary.Rented,
            LateReturn: summary.LateReturn,
            Unavailable: summary.Unavailable,
            InService: summary.InService);
    }
}
