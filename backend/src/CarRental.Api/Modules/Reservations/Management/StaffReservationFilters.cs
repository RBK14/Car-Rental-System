using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Shared search and term filters for staff reservation list and counts.
/// </summary>
internal static class StaffReservationFilters
{
    /// <summary>
    /// Applies optional search (number or customer) and term overlap filters.
    /// </summary>
    public static IQueryable<Reservation> Apply(
        IQueryable<Reservation> reservations,
        ICustomerDirectory customers,
        string? search,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = LikePattern.Contains(search);
            var matchingCustomers = customers.FindMatchingIds(search);
            reservations = reservations.Where(reservation =>
                EF.Functions.ILike(reservation.Number, pattern, LikePattern.EscapeCharacter)
                || matchingCustomers.Contains(reservation.CustomerId));
        }

        if (from is { } fromValue)
        {
            var fromUtc = fromValue.ToUniversalTime();
            reservations = reservations.Where(reservation => reservation.EndAt > fromUtc);
        }

        if (to is { } toValue)
        {
            var toUtc = toValue.ToUniversalTime();
            reservations = reservations.Where(reservation => reservation.StartAt < toUtc);
        }

        return reservations;
    }
}
