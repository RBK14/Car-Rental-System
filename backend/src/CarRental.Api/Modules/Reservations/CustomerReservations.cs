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
}
