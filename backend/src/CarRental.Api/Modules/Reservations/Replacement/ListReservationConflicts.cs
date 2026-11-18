using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Management;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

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
        var now = timeProvider.GetUtcNow();
        var blocksCar = BlockingRentals.BlocksCar(now);

        var rows = await (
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
            }).ToListAsync(cancellationToken);

        var contacts = (await customers.ListAsync(
                rows.Select(row => row.CustomerId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(contact => contact.Id);

        IReadOnlyList<ReservationConflictItem> items = rows.Select(row =>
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

        return TypedResults.Ok(items);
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
