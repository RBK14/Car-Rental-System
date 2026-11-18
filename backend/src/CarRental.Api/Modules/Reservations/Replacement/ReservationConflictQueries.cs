using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Management;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Shared reads for pending/confirmed reservations whose car is blocked by a late or overdue rental (RB-27).
/// </summary>
internal static class ReservationConflictQueries
{
    /// <summary>
    /// All conflicts, ordered by start time.
    /// </summary>
    public static Task<IReadOnlyList<ReservationConflictItem>> ListAsync(
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        ListAsync(dbContext, cars, customers, now, limit: null, cancellationToken);

    /// <summary>
    /// Conflicts with an optional item limit, and the total count before the limit.
    /// </summary>
    public static async Task<(int Count, IReadOnlyList<ReservationConflictItem> Items)> ListWithCountAsync(
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        DateTimeOffset now,
        int limit,
        CancellationToken cancellationToken)
    {
        var items = await ListAsync(dbContext, cars, customers, now, limit, cancellationToken);
        var count = await CountAsync(dbContext, now, cancellationToken);
        return (count, items);
    }

    private static async Task<int> CountAsync(
        AppDbContext dbContext,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var blocksCar = BlockingRentals.BlocksCar(now);

        return await (
            from reservation in dbContext.Reservations.AsNoTracking()
            where reservation.Status == ReservationStatus.PendingPayment
                || reservation.Status == ReservationStatus.Confirmed
            from blocking in dbContext.Reservations.AsNoTracking().Where(blocksCar)
            where blocking.CarId == reservation.CarId
                && blocking.Id != reservation.Id
                && reservation.StartAt >= blocking.EndAt
            select reservation.Id).CountAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<ReservationConflictItem>> ListAsync(
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        DateTimeOffset now,
        int? limit,
        CancellationToken cancellationToken)
    {
        var blocksCar = BlockingRentals.BlocksCar(now);

        var query =
            from reservation in dbContext.Reservations.AsNoTracking()
            where reservation.Status == ReservationStatus.PendingPayment
                || reservation.Status == ReservationStatus.Confirmed
            from blocking in dbContext.Reservations.AsNoTracking().Where(blocksCar)
            where blocking.CarId == reservation.CarId
                && blocking.Id != reservation.Id
                && reservation.StartAt >= blocking.EndAt
            join car in cars.Cars on reservation.CarId equals car.Id
            orderby reservation.StartAt
            select new ConflictRow
            {
                Id = reservation.Id,
                Number = reservation.Number,
                Status = reservation.Status,
                StartAt = reservation.StartAt,
                EndAt = reservation.EndAt,
                CustomerId = reservation.CustomerId,
                Car = car,
                BlockingId = blocking.Id,
                BlockingNumber = blocking.Number,
                BlockingStatus = blocking.Status,
                BlockingEndAt = blocking.EndAt,
            };

        if (limit is { } take)
        {
            query = query.Take(take);
        }

        var rows = await query.ToListAsync(cancellationToken);

        var contacts = (await customers.ListAsync(
                rows.Select(row => row.CustomerId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(contact => contact.Id);

        return rows.Select(row =>
        {
            var customer = contacts.TryGetValue(row.CustomerId, out var contact)
                ? StaffReservationQueries.ToCustomer(contact)
                : new StaffReservationCustomer(row.CustomerId, string.Empty, string.Empty, string.Empty, null);

            return new ReservationConflictItem(
                row.Id,
                row.Number,
                row.Status,
                row.StartAt,
                row.EndAt,
                customer,
                StaffReservationQueries.ToCar(row.Car),
                new BlockingRental(
                    row.BlockingId,
                    row.BlockingNumber,
                    row.BlockingStatus,
                    row.BlockingEndAt));
        }).ToList();
    }

    private sealed class ConflictRow
    {
        public long Id { get; init; }

        public string Number { get; init; } = string.Empty;

        public ReservationStatus Status { get; init; }

        public DateTimeOffset StartAt { get; init; }

        public DateTimeOffset EndAt { get; init; }

        public long CustomerId { get; init; }

        public CatalogCar Car { get; init; } = null!;

        public long BlockingId { get; init; }

        public string BlockingNumber { get; init; } = string.Empty;

        public ReservationStatus BlockingStatus { get; init; }

        public DateTimeOffset BlockingEndAt { get; init; }
    }
}
