using CarRental.Api.Infrastructure.Persistence;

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

        return await dbContext.Reservations
            .AsNoTracking()
            .Where(reservation => ids.Contains(reservation.CustomerId))
            .GroupBy(reservation => reservation.CustomerId)
            .Select(customer => new
            {
                CustomerId = customer.Key,
                Count = customer.Count(),
                LastReservationAt = customer.Max(reservation => reservation.CreatedAt),
            })
            .ToDictionaryAsync(
                row => row.CustomerId,
                row => new CustomerReservationStats(row.Count, row.LastReservationAt),
                cancellationToken);
    }
}
