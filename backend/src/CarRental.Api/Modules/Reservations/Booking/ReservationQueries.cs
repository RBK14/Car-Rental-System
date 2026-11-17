using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Domain;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Shared reads and response mapping for customer reservation endpoints.
/// </summary>
internal static class ReservationQueries
{
    /// <summary>
    /// Projects reservations to the response columns, with the outstanding balance computed in SQL (RB-29).
    /// </summary>
    public static IQueryable<ReservationRow> ToRows(IQueryable<Reservation> reservations) =>
        reservations.Select(reservation => new ReservationRow
        {
            Id = reservation.Id,
            Number = reservation.Number,
            Status = reservation.Status,
            CarId = reservation.CarId,
            CategoryId = reservation.CategoryId,
            Transmission = reservation.Transmission,
            StartAt = reservation.StartAt,
            EndAt = reservation.EndAt,
            DailyRate = reservation.DailyRate,
            Days = reservation.Days,
            TotalPrice = reservation.TotalPrice,
            PenaltyAmount = reservation.PenaltyAmount,
            Balance = reservation.TotalPrice
                + reservation.PenaltyAmount
                - (reservation.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m),
            CreatedAt = reservation.CreatedAt,
        });

    /// <summary>
    /// Finds a reservation owned by <paramref name="customerId"/>, or <see cref="Errors.Reservations.NotFound"/>
    /// (also for someone else's reservation).
    /// </summary>
    public static async Task<ErrorOr<ReservationResponse>> FindForCustomerAsync(
        AppDbContext dbContext,
        long id,
        long customerId,
        CancellationToken cancellationToken)
    {
        var row = await ToRows(
                dbContext.Reservations.AsNoTracking()
                    .Where(reservation => reservation.Id == id && reservation.CustomerId == customerId))
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? Errors.Reservations.NotFound : row.ToResponse();
    }

    public static ReservationResponse ToResponse(Reservation reservation) =>
        new(
            reservation.Id,
            reservation.Number,
            reservation.Status,
            reservation.CarId,
            reservation.CategoryId,
            reservation.Transmission,
            reservation.StartAt,
            reservation.EndAt,
            reservation.DailyRate,
            reservation.Days,
            reservation.TotalPrice,
            reservation.PenaltyAmount,
            reservation.Balance,
            reservation.CreatedAt);

    /// <summary>
    /// Database projection of a reservation. A class with settable properties rather than
    /// <see cref="ReservationResponse"/>, so EF Core can translate sorting by its properties.
    /// </summary>
    internal sealed class ReservationRow
    {
        public long Id { get; init; }

        public string Number { get; init; } = string.Empty;

        public ReservationStatus Status { get; init; }

        public long CarId { get; init; }

        public long CategoryId { get; init; }

        public Transmission Transmission { get; init; }

        public DateTimeOffset StartAt { get; init; }

        public DateTimeOffset EndAt { get; init; }

        public decimal DailyRate { get; init; }

        public int Days { get; init; }

        public decimal TotalPrice { get; init; }

        public decimal PenaltyAmount { get; init; }

        public decimal Balance { get; init; }

        public DateTimeOffset CreatedAt { get; init; }

        public ReservationResponse ToResponse() =>
            new(
                Id,
                Number,
                Status,
                CarId,
                CategoryId,
                Transmission,
                StartAt,
                EndAt,
                DailyRate,
                Days,
                TotalPrice,
                PenaltyAmount,
                Balance,
                CreatedAt);
    }
}
