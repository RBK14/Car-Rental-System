using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations.Domain;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations;

/// <summary>
/// <see cref="ICustomerReservations"/> backed by the reservations table.
/// </summary>
internal sealed class CustomerReservations(AppDbContext dbContext) : ICustomerReservations
{
    public async Task<IReadOnlyList<CustomerReservationSummary>> ListAsync(
        long customerId,
        CancellationToken cancellationToken) =>
        await dbContext.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.CustomerId == customerId)
            .OrderByDescending(reservation => reservation.StartAt)
            .ThenByDescending(reservation => reservation.Id)
            .Select(reservation => new CustomerReservationSummary(
                reservation.Id,
                reservation.Number,
                reservation.Status,
                reservation.StartAt,
                reservation.EndAt,
                reservation.TotalPrice))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<long, CustomerReservationStats>> GetStatsAsync(
        IReadOnlyCollection<long> customerIds,
        CancellationToken cancellationToken)
    {
        if (customerIds.Count == 0)
        {
            return new Dictionary<long, CustomerReservationStats>();
        }

        var ids = customerIds as ICollection<long> ?? customerIds.ToArray();
        var reservations = dbContext.Reservations
            .AsNoTracking()
            .Where(reservation => ids.Contains(reservation.CustomerId));

        var usage = await reservations
            .GroupBy(reservation => reservation.CustomerId)
            .Select(customer => new
            {
                CustomerId = customer.Key,
                Count = customer.Count(),
                LastReservationAt = customer.Max(reservation => reservation.CreatedAt),
            })
            .ToListAsync(cancellationToken);

        var debts = await ReservationBalances.OutstandingByCustomer(reservations)
            .ToDictionaryAsync(debt => debt.CustomerId, debt => debt.Amount, cancellationToken);

        return usage.ToDictionary(
            row => row.CustomerId,
            row => new CustomerReservationStats(
                row.Count,
                row.LastReservationAt,
                debts.GetValueOrDefault(row.CustomerId)));
    }

    public IQueryable<long> FindCustomerIdsWithBalance() =>
        dbContext.Reservations
            .AsNoTracking()
            .Where(ReservationBalances.IsOutstanding)
            .Select(reservation => reservation.CustomerId);
}
