using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Domain;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Shared reads and response mapping for staff reservation endpoints.
/// </summary>
internal static class StaffReservationQueries
{
    /// <summary>
    /// Projects reservations joined with catalog cars to the list-row columns, with balance in SQL (RB-29).
    /// </summary>
    public static IQueryable<StaffReservationRow> ToRows(
        IQueryable<Reservation> reservations,
        IQueryable<CatalogCar> cars) =>
        from reservation in reservations
        join car in cars on reservation.CarId equals car.Id
        select new StaffReservationRow
        {
            Id = reservation.Id,
            Number = reservation.Number,
            Status = reservation.Status,
            CustomerId = reservation.CustomerId,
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
            CarId = car.Id,
            RegistrationNumber = car.RegistrationNumber,
            Make = car.Make,
            Model = car.Model,
            CategoryId = car.CategoryId,
            Category = car.Category,
            Transmission = car.Transmission,
        };

    /// <summary>
    /// Loads staff details of a reservation, or <see cref="Errors.Reservations.NotFound"/>.
    /// </summary>
    public static async Task<ErrorOr<StaffReservationDetails>> FindDetailsAsync(
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        long id,
        CancellationToken cancellationToken)
    {
        var reservation = await dbContext.Reservations.AsNoTracking()
            .Include(existing => existing.Payments)
            .Include(existing => existing.HandoverProtocols)
            .Include(existing => existing.History)
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (reservation is null)
        {
            return Errors.Reservations.NotFound;
        }

        var car = await cars.FindAsync(reservation.CarId, cancellationToken);
        if (car is null)
        {
            return Errors.Reservations.NotFound;
        }

        var contacts = await customers.ListAsync([reservation.CustomerId], cancellationToken);
        if (contacts.Count == 0)
        {
            return Errors.Reservations.NotFound;
        }

        var customer = contacts[0];

        return ToDetails(reservation, customer, car);
    }

    public static StaffReservationDetails ToDetails(
        Reservation reservation,
        CustomerContact customer,
        CatalogCar car) =>
        new(
            reservation.Id,
            reservation.Number,
            reservation.Status,
            reservation.StartAt,
            reservation.EndAt,
            reservation.DailyRate,
            reservation.Days,
            reservation.TotalPrice,
            reservation.PenaltyAmount,
            reservation.PenaltyReason,
            reservation.Balance,
            reservation.Notes,
            reservation.CreatedAt,
            ToCustomer(customer),
            ToCarDetails(car),
            reservation.Payments
                .OrderBy(payment => payment.PaidAt)
                .Select(payment => new StaffPaymentItem(payment.Id, payment.Amount, payment.PaidAt))
                .ToList(),
            reservation.HandoverProtocols
                .OrderBy(protocol => protocol.OccurredAt)
                .Select(protocol => new StaffHandoverProtocolItem(
                    protocol.Id,
                    protocol.Kind,
                    protocol.OccurredAt,
                    protocol.Mileage,
                    protocol.EnergyLevel,
                    protocol.Note,
                    protocol.PerformedBy))
                .ToList(),
            reservation.History
                .OrderBy(entry => entry.ChangedAt)
                .Select(entry => new StaffReservationHistoryItem(
                    entry.Id,
                    entry.Event,
                    entry.FromStatus,
                    entry.ToStatus,
                    entry.OldCarId,
                    entry.NewCarId,
                    entry.OldEndAt,
                    entry.NewEndAt,
                    entry.PenaltyAmount,
                    entry.PenaltyReason,
                    entry.ChangedBy,
                    entry.ChangedAt,
                    entry.Note))
                .ToList());

    public static StaffReservationCustomer ToCustomer(CustomerContact customer) =>
        new(customer.Id, customer.FirstName, customer.LastName, customer.Email, customer.PhoneNumber);

    public static StaffReservationCarSummary ToCar(CatalogCar car) =>
        new(
            car.Id,
            car.RegistrationNumber,
            car.Make,
            car.Model,
            car.CategoryId,
            car.Category,
            car.Transmission);

    public static StaffReservationCarDetails ToCarDetails(CatalogCar car) =>
        new(
            car.Id,
            car.RegistrationNumber,
            car.Make,
            car.Model,
            car.CategoryId,
            car.Category,
            car.Transmission,
            car.Mileage);

    /// <summary>
    /// Database projection of a staff reservation list row.
    /// </summary>
    internal sealed class StaffReservationRow
    {
        public long Id { get; init; }

        public string Number { get; init; } = string.Empty;

        public ReservationStatus Status { get; init; }

        public long CustomerId { get; init; }

        public DateTimeOffset StartAt { get; init; }

        public DateTimeOffset EndAt { get; init; }

        public decimal DailyRate { get; init; }

        public int Days { get; init; }

        public decimal TotalPrice { get; init; }

        public decimal PenaltyAmount { get; init; }

        public decimal Balance { get; init; }

        public DateTimeOffset CreatedAt { get; init; }

        public long CarId { get; init; }

        public string RegistrationNumber { get; init; } = string.Empty;

        public string Make { get; init; } = string.Empty;

        public string Model { get; init; } = string.Empty;

        public long CategoryId { get; init; }

        public string Category { get; init; } = string.Empty;

        public Transmission Transmission { get; init; }

        public StaffReservationListItem ToListItem(StaffReservationCustomer customer) =>
            new(
                Id,
                Number,
                Status,
                StartAt,
                EndAt,
                DailyRate,
                Days,
                TotalPrice,
                PenaltyAmount,
                Balance,
                CreatedAt,
                customer,
                new StaffReservationCarSummary(
                    CarId, RegistrationNumber, Make, Model, CategoryId, Category, Transmission));
    }
}
