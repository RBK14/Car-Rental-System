using System.Security.Claims;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Customer reservation booking. Mapped into the customer-only <c>/api/reservations</c> group.
/// </summary>
internal static class ReservationEndpoints
{
    /// <summary>
    /// Period overlap on an active reservation, or a car whose category/transmission changed after it was read.
    /// </summary>
    private static readonly DatabaseErrorMap CreateErrors = new DatabaseErrorMap()
        .OnConstraint("ex_reservations_car_period", Errors.Reservations.Overlap)
        .OnConstraint("fk_reservations_cars_car_category_transmission", Errors.Reservations.CarUnavailable);

    public static RouteGroupBuilder MapReservationEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapPost("/", CreateReservationAsync)
            .WithName("CreateReservation")
            .WithValidation<CreateReservationRequest>()
            .Produces<ReservationResponse>(StatusCodes.Status201Created)
            .ProducesErrors(
                Errors.Reservations.CarNotFound,
                Errors.Reservations.CarUnavailable,
                Errors.Reservations.StartInPast,
                Errors.Reservations.Overlap);

        return group;
    }

    /// <summary>
    /// Creates a reservation in <see cref="ReservationStatus.PendingPayment"/> with a frozen daily rate and a
    /// <see cref="ReservationEvent.Created"/> history entry. Re-checks availability in the write (RB-04).
    /// </summary>
    private static async Task<IResult> CreateReservationAsync(
        CreateReservationRequest request,
        ClaimsPrincipal principal,
        ICarCatalogQuery cars,
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var carId = request.CarId!.Value;
        var car = await cars.FindAsync(carId, cancellationToken);
        if (car is null)
        {
            return ToProblem(Errors.Reservations.CarNotFound);
        }

        if (car.Status != CarStatus.Available)
        {
            return ToProblem(Errors.Reservations.CarUnavailable);
        }

        var hasLateReturn = await dbContext.Reservations.AsNoTracking()
            .AnyAsync(
                reservation => reservation.CarId == carId && reservation.Status == ReservationStatus.LateReturn,
                cancellationToken);
        if (hasLateReturn)
        {
            return ToProblem(Errors.Reservations.CarUnavailable);
        }

        var now = timeProvider.GetUtcNow();
        var customerId = principal.GetUserId();
        var sequence = await dbContext.Database.SqlQueryRaw<long>(
                $"SELECT nextval('{ReservationsSchema.Name}.{ReservationsModelConfiguration.NumberSequence}') AS \"Value\"")
            .SingleAsync(cancellationToken);
        var number = FormattableString.Invariant($"R-{now.Year}-{sequence:D6}");

        var created = Reservation.Create(
            number,
            customerId,
            car.Id,
            car.CategoryId,
            car.Transmission,
            car.DailyRate,
            request.StartAt!.Value,
            request.EndAt!.Value,
            now,
            customerId);
        if (created.IsError)
        {
            return created.Errors
                .Select(AtCreateField)
                .ToList()
                .ToProblem();
        }

        var reservation = created.Value;
        dbContext.Reservations.Add(reservation);

        var saved = await dbContext.TrySaveChangesAsync(CreateErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Created(
            $"{ApiEndpoints.ReservationsPrefix}/{reservation.Id}",
            ToResponse(reservation));
    }

    private static Error AtCreateField(Error error) => error.Code switch
    {
        var code when code == Errors.Reservations.StartInPast.Code => AtField(error, "startAt"),
        var code when code == Errors.Reservations.InvalidEndAt.Code => AtField(error, "endAt"),
        _ => error,
    };

    private static Error AtField(Error error, string field) => Error.Validation(
        error.Code,
        error.Description,
        new Dictionary<string, object> { [ErrorOrResultExtensions.FieldMetadataKey] = field });

    private static IResult ToProblem(Error error) => new List<Error> { error }.ToProblem();

    private static ReservationResponse ToResponse(Reservation reservation) =>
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
            reservation.CreatedAt);
}
