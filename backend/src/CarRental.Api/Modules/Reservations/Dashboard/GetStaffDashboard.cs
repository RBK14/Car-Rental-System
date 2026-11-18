using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Handover;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.Modules.Reservations.Replacement;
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

    public static readonly TimeSpan MaxDateRange = TimeSpan.FromHours(48);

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
        IRentalStatus rentalStatus,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var from = query.From!.Value.ToUniversalTime();
        var to = query.To!.Value.ToUniversalTime();
        var limit = query.Limit;
        var now = timeProvider.GetUtcNow().ToUniversalTime();
        var blocksCar = BlockingRentals.BlocksCar(now);

        var pickupsQuery = dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                (reservation.Status == ReservationStatus.PendingPayment
                    || reservation.Status == ReservationStatus.Confirmed)
                && reservation.StartAt >= from
                && reservation.StartAt < to);

        var returnsQuery = dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                (reservation.Status == ReservationStatus.CarIssued
                    || reservation.Status == ReservationStatus.LateReturn)
                && reservation.EndAt >= from
                && reservation.EndAt < to);

        var activeRentalsQuery = dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                reservation.Status == ReservationStatus.CarIssued
                || reservation.Status == ReservationStatus.LateReturn);

        var lateReturnsQuery = dbContext.Reservations.AsNoTracking().Where(blocksCar);

        var pendingPaymentsQuery = dbContext.Reservations.AsNoTracking()
            .Where(reservation => reservation.Status == ReservationStatus.PendingPayment);

        var outstandingBalancesQuery = dbContext.Reservations.AsNoTracking()
            .Where(reservation =>
                (reservation.Status == ReservationStatus.CarIssued
                    || reservation.Status == ReservationStatus.LateReturn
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

        var fleet = await BuildFleetAsync(cars, rentalStatus, from, to, cancellationToken);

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

    private static async Task<StaffDashboardFleet> BuildFleetAsync(
        ICarCatalog cars,
        IRentalStatus rentalStatus,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var fleetCars = await cars.Cars
            .Where(car => car.Status != CarStatus.Retired)
            .Select(car => new { car.Id, car.Status, car.UnavailableReason })
            .ToListAsync(cancellationToken);

        var derived = await rentalStatus.GetAsync(
            fleetCars.Select(car => car.Id).ToArray(),
            from,
            to,
            cancellationToken);

        var available = 0;
        var reserved = 0;
        var rented = 0;
        var lateReturn = 0;
        var unavailable = 0;
        var inService = 0;

        foreach (var car in fleetCars)
        {
            if (derived.TryGetValue(car.Id, out var status))
            {
                switch (status)
                {
                    case RentalStatus.LateReturn:
                        lateReturn++;
                        continue;
                    case RentalStatus.Rented:
                        rented++;
                        continue;
                    case RentalStatus.Reserved when car.Status != CarStatus.Unavailable:
                        reserved++;
                        continue;
                }
            }

            if (car.Status == CarStatus.Unavailable)
            {
                unavailable++;
                if (string.Equals(car.UnavailableReason, ReturnCar.ServiceReason, StringComparison.Ordinal))
                {
                    inService++;
                }

                continue;
            }

            available++;
        }

        return new StaffDashboardFleet(
            Total: available + reserved + rented + lateReturn + unavailable,
            Available: available,
            Reserved: reserved,
            Rented: rented,
            LateReturn: lateReturn,
            Unavailable: unavailable,
            InService: inService);
    }
}
