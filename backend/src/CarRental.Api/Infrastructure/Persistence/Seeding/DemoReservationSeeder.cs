using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Persistence;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Time;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Seeds the demo reservations (<see cref="DemoReservations"/>) and the demo car statuses. Every reservation goes
/// through the domain methods with historic times, in the order of creation. Everything happens in one transaction,
/// so an interrupted run leaves nothing and can be repeated; nothing is done when a reservation already exists or
/// a demo account or seeded car is missing.
/// </summary>
internal sealed partial class DemoReservationSeeder(
    AppDbContext dbContext,
    TimeProvider timeProvider,
    BusinessCalendar calendar,
    ILogger<DemoReservationSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var seeded = await dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            async attemptCancellationToken =>
            {
                // A failed attempt may leave tracked entities behind; a retry must start clean.
                dbContext.ChangeTracker.Clear();

                return await SeedInTransactionAsync(attemptCancellationToken);
            },
            cancellationToken);

        if (seeded)
        {
            LogSeeded(logger);
        }
    }

    /// <summary>
    /// Applies the steps of <paramref name="plan"/> to a new reservation. A pure function of its arguments (no
    /// database), so the scenarios can be checked at any time of day.
    /// </summary>
    /// <param name="plan">Scenario.</param>
    /// <param name="number">Reservation number.</param>
    /// <param name="userId">Id of an account by e-mail.</param>
    /// <param name="car">Car by registration number.</param>
    /// <param name="mileage">Protocol mileage from <see cref="DemoReservations.PlanMileage"/>, if the car is issued.</param>
    /// <param name="onReturn">Called with the registration number and the return mileage, to update the car.</param>
    public static Reservation Materialize(
        DemoReservation plan,
        string number,
        Func<string, long> userId,
        Func<string, DemoCarInfo> car,
        DemoMileage? mileage,
        Action<string, int> onReturn)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var customerId = userId(plan.Customer);
        var booked = car(plan.Car);
        var reservation = Unwrap(
            plan,
            Reservation.Create(
                number,
                customerId,
                booked.Id,
                booked.CategoryId,
                booked.Transmission,
                plan.DailyRate ?? booked.DailyRate,
                plan.StartAt,
                plan.EndAt,
                plan.CreatedAt,
                customerId));

        foreach (var step in plan.Steps)
        {
            switch (step)
            {
                case DemoPayStep pay:
                    Unwrap(plan, reservation.Pay(pay.Amount ?? BalanceOf(reservation), customerId, pay.At));
                    break;
                case DemoIssueStep issue:
                    Unwrap(plan, reservation.Issue(
                        (mileage ?? throw Missing(plan)).Issue, issue.Energy, issue.Note, userId(issue.Staff), issue.At));
                    break;
                case DemoLateStep late:
                    Unwrap(plan, reservation.MarkLate(userId(late.Staff), late.At));
                    break;
                case DemoExtendStep extend:
                    Unwrap(plan, reservation.ExtendTerm(
                        extend.NewEndAt, extend.Penalty, extend.PenaltyReason, userId(extend.Staff), extend.At));
                    break;
                case DemoReplaceStep replace:
                    var replacement = car(replace.NewCar);
                    Unwrap(plan, reservation.ReplaceCar(
                        replacement.Id, replacement.CategoryId, replacement.Transmission, userId(replace.Staff), replace.At));
                    break;
                case DemoReturnStep returned:
                    var returnMileage = (mileage ?? throw Missing(plan)).Return ?? throw Missing(plan);
                    Unwrap(plan, reservation.Return(
                        returnMileage, returned.Energy, returned.Note, userId(returned.Staff), returned.At));
                    onReturn(plan.FinalCar, returnMileage);
                    break;
                case DemoCancelStep cancel:
                    Unwrap(plan, reservation.Cancel(userId(cancel.Actor), cancel.At));
                    break;
                case DemoNoShowStep noShow:
                    Unwrap(plan, reservation.MarkNoShow(userId(noShow.Staff), noShow.At));
                    break;
                default:
                    throw new InvalidOperationException($"Unknown demo step {step.GetType().Name}.");
            }
        }

        reservation.UpdateNotes(plan.Notes);

        return reservation;
    }

    // Total price is a generated column, so the amount comes from the price policy (an extension changes it).
    private static decimal BalanceOf(Reservation reservation) =>
        PricePolicy.TotalPrice(reservation.DailyRate, reservation.StartAt, reservation.EndAt)
        + reservation.PenaltyAmount
        - reservation.Payments.Sum(payment => payment.Amount);

    private static InvalidOperationException Missing(DemoReservation plan) =>
        new($"Demo reservation {plan.Key}: no mileage planned.");

    private static T Unwrap<T>(DemoReservation plan, ErrorOr<T> result) =>
        result.IsError
            ? throw new InvalidOperationException(
                $"Demo reservation {plan.Key} failed: {string.Join(", ", result.Errors.Select(error => error.Code))}.")
            : result.Value;

    private async Task<bool> SeedInTransactionAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Reservations.AnyAsync(cancellationToken))
        {
            LogSkippedExisting(logger);
            return false;
        }

        var emails = DemoAccounts.All.Select(account => account.Email).ToList();
        var users = (await dbContext.Users.AsNoTracking()
                .Where(user => emails.Contains(user.Email!))
                .Select(user => new { user.Email, user.Id })
                .ToListAsync(cancellationToken))
            .ToDictionary(user => user.Email!, user => user.Id, StringComparer.OrdinalIgnoreCase);
        var missingAccounts = emails.Where(email => !users.ContainsKey(email)).ToList();
        if (missingAccounts.Count > 0)
        {
            LogSkippedMissing(logger, string.Join(", ", missingAccounts));
            return false;
        }

        var registrations = FleetSeedData.Cars.Select(seed => seed.RegistrationNumber).ToList();
        var cars = await dbContext.Cars
            .Where(car => registrations.Contains(car.RegistrationNumber))
            .ToDictionaryAsync(car => car.RegistrationNumber, cancellationToken);
        var missingCars = registrations.Where(registration => !cars.ContainsKey(registration)).ToList();
        if (missingCars.Count > 0)
        {
            LogSkippedMissing(logger, string.Join(", ", missingCars));
            return false;
        }

        var rates = await dbContext.Categories.AsNoTracking()
            .ToDictionaryAsync(category => category.Id, category => category.DailyRate, cancellationToken);
        var infos = cars.ToDictionary(
            pair => pair.Key,
            pair => new DemoCarInfo(
                pair.Value.Id,
                pair.Value.CategoryId,
                pair.Value.Transmission,
                rates[pair.Value.CategoryId]));

        var now = timeProvider.GetUtcNow().ToUniversalTime();
        var plans = DemoReservations.Build(new DemoClock(now, calendar));
        DemoReservations.Validate(plans, now);
        var mileages = DemoReservations.PlanMileage(plans, registration => cars[registration].Mileage);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Creation order decides the numbers and the ids; equal times keep the order of the definitions.
        foreach (var plan in plans.OrderBy(plan => plan.CreatedAt))
        {
            var sequence = await dbContext.Database
                .SqlQueryRaw<long>(
                    $"SELECT nextval('{ReservationsSchema.Name}.{ReservationsModelConfiguration.NumberSequence}') AS \"Value\"")
                .SingleAsync(cancellationToken);
            var number = FormattableString.Invariant($"R-{plan.CreatedAt.ToUniversalTime().Year}-{sequence:D6}");

            var reservation = Materialize(
                plan,
                number,
                email => users[email],
                registration => infos[registration],
                mileages.GetValueOrDefault(plan.Key),
                (registration, mileage) => cars[registration].RecordMileage(mileage));
            dbContext.Reservations.Add(reservation);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        foreach (var status in DemoReservations.CarStatuses)
        {
            var lastEvent = plans
                .Where(plan => plan.Car == status.Car || plan.FinalCar == status.Car)
                .Select(plan => plan.LastEventAt)
                .DefaultIfEmpty(now)
                .Max();
            var changedAt = lastEvent + status.After;
            if (changedAt > now)
            {
                changedAt = now;
            }

            dbContext.CarStatusHistory.Add(
                cars[status.Car].ChangeStatus(status.Status, status.Reason, users[status.Staff], changedAt));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Created the demo reservations and car statuses.")]
    private static partial void LogSeeded(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Demo reservations skipped: reservations already exist.")]
    private static partial void LogSkippedExisting(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Demo reservations skipped: missing demo accounts or seeded cars: {Missing}.")]
    private static partial void LogSkippedMissing(ILogger logger, string missing);
}

/// <summary>The data of a car that the reservation scenarios need.</summary>
internal sealed record DemoCarInfo(long Id, long CategoryId, Transmission Transmission, decimal DailyRate);
