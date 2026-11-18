using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Management;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Replacement;

/// <summary>
/// Shared reads for pending/confirmed reservations that cannot get their car (RB-27): the car is blocked by a late or
/// overdue rental, or it is Unavailable or Retired.
/// </summary>
internal static class ReservationConflictQueries
{
    /// <summary>
    /// All conflicts, ordered by start time.
    /// </summary>
    public static async Task<IReadOnlyList<ReservationConflictItem>> ListAsync(
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var (_, items) = await ListWithCountAsync(dbContext, cars, customers, now, limit: null, cancellationToken);
        return items;
    }

    /// <summary>
    /// Conflicts with an optional item limit, and the total count before the limit.
    /// </summary>
    public static async Task<(int Count, IReadOnlyList<ReservationConflictItem> Items)> ListWithCountAsync(
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        DateTimeOffset now,
        int? limit,
        CancellationToken cancellationToken)
    {
        var nowUtc = now.ToUniversalTime();
        var blocksCar = BlockingRentals.BlocksCar(nowUtc);

        var blocked = await (
            from reservation in dbContext.Reservations.AsNoTracking().Where(ReservationStatuses.IsBeforeIssue)
            from blocking in dbContext.Reservations.AsNoTracking().Where(blocksCar)
            where blocking.CarId == reservation.CarId
                && blocking.Id != reservation.Id
                && reservation.StartAt >= blocking.EndAt
            join car in cars.Cars on reservation.CarId equals car.Id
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
            }).ToListAsync(cancellationToken);

        var outOfService = await (
            from reservation in dbContext.Reservations.AsNoTracking().Where(ReservationStatuses.IsBeforeIssue)
            join car in cars.Cars on reservation.CarId equals car.Id
            where reservation.EndAt > nowUtc && car.Status != CarStatus.Available
            select new ConflictRow
            {
                Id = reservation.Id,
                Number = reservation.Number,
                Status = reservation.Status,
                StartAt = reservation.StartAt,
                EndAt = reservation.EndAt,
                CustomerId = reservation.CustomerId,
                Car = car,
            }).ToListAsync(cancellationToken);

        // A reservation matching both sources is reported once, as a blocking rental.
        var merged = blocked
            .GroupBy(row => row.Id)
            .Select(group => group.OrderBy(row => row.BlockingEndAt).First())
            .Concat(outOfService.Where(row => blocked.All(other => other.Id != row.Id)))
            .OrderBy(row => row.StartAt)
            .ThenBy(row => row.Id)
            .ToList();

        var page = limit is { } take ? merged.Take(take).ToList() : merged;

        var contacts = (await customers.ListAsync(
                page.Select(row => row.CustomerId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(contact => contact.Id);

        IReadOnlyList<ReservationConflictItem> items = page.Select(row =>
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
                row.Kind,
                row.BlockingId is { } blockingId
                    ? new BlockingRental(blockingId, row.BlockingNumber!, row.BlockingStatus!.Value, row.BlockingEndAt!.Value)
                    : null,
                row.Kind == ReservationConflictKind.CarUnavailable ? row.Car.UnavailableReason : null);
        }).ToList();

        return (merged.Count, items);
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

        public long? BlockingId { get; init; }

        public string? BlockingNumber { get; init; }

        public ReservationStatus? BlockingStatus { get; init; }

        public DateTimeOffset? BlockingEndAt { get; init; }

        public ReservationConflictKind Kind =>
            BlockingId is not null ? ReservationConflictKind.BlockingRental
            : Car.Status == CarStatus.Retired ? ReservationConflictKind.CarRetired
            : ReservationConflictKind.CarUnavailable;
    }
}
