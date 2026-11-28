using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Photos;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Paging;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Shared reads for the car endpoints: projection to the response columns and lookup by id.
/// </summary>
internal static class CarQueries
{
    /// <summary>
    /// Projects cars to the columns of the response, with the make and model names and the name of the category from
    /// <paramref name="priceList"/>.
    /// </summary>
    public static IQueryable<CarRow> ToRows(IQueryable<Car> cars, IPriceList priceList) =>
        from car in cars
        join category in priceList.Categories on car.CategoryId equals category.Id
        select new CarRow
        {
            Id = car.Id,
            RegistrationNumber = car.RegistrationNumber,
            MakeId = car.Model.MakeId,
            Make = car.Model.Make.Name,
            ModelId = car.ModelId,
            Model = car.Model.Name,
            CategoryId = car.CategoryId,
            Category = category.Name,
            Transmission = car.Transmission,
            Drivetrain = car.Drivetrain,
            FuelType = car.FuelType,
            Seats = car.Seats,
            Mileage = car.Mileage,
            Status = car.Status,
            UnavailableReason = car.UnavailableReason,
            PhotoPath = car.PhotoPath,
            Equipment = car.Equipment
                .OrderBy(item => item.Name)
                .Select(item => new CarEquipmentResponse(item.Id, item.Name))
                .ToList(),
        };

    /// <summary>
    /// The car with the id as a response, with its current status, or <c>Fleet.CarNotFound</c>.
    /// </summary>
    public static async Task<ErrorOr<CarResponse>> FindAsync(
        AppDbContext dbContext,
        IPriceList priceList,
        IRentalStatus rentalStatus,
        long id,
        CancellationToken cancellationToken)
    {
        var row = await ToRows(dbContext.Cars.AsNoTracking().Where(car => car.Id == id), priceList)
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return Errors.Fleet.CarNotFound;
        }

        var derived = await rentalStatus.GetAsync([row.Id], cancellationToken);

        return row.ToResponse(derived);
    }

    /// <summary>
    /// Converts a page of rows to responses, resolving the current status of all its cars with one call.
    /// </summary>
    public static async Task<PagedResult<CarResponse>> ToResponsesAsync(
        PagedResult<CarRow> page,
        IRentalStatus rentalStatus,
        CancellationToken cancellationToken)
    {
        var derived = await rentalStatus.GetAsync(page.Items.Select(row => row.Id).ToArray(), cancellationToken);

        return page.Map(row => row.ToResponse(derived));
    }

    /// <summary>
    /// Database projection of a car. A class with settable properties rather than <see cref="CarResponse"/>, so EF
    /// Core can translate sorting by its properties.
    /// </summary>
    internal sealed class CarRow
    {
        public long Id { get; init; }

        public string RegistrationNumber { get; init; } = string.Empty;

        public long MakeId { get; init; }

        public string Make { get; init; } = string.Empty;

        public long ModelId { get; init; }

        public string Model { get; init; } = string.Empty;

        public long CategoryId { get; init; }

        public string Category { get; init; } = string.Empty;

        public Transmission Transmission { get; init; }

        public Drivetrain Drivetrain { get; init; }

        public FuelType FuelType { get; init; }

        public int Seats { get; init; }

        public int Mileage { get; init; }

        public CarStatus Status { get; init; }

        public string? UnavailableReason { get; init; }

        public string? PhotoPath { get; init; }

        public List<CarEquipmentResponse> Equipment { get; init; } = [];

        /// <param name="derived">Statuses derived from reservations, by car id; a car without one is omitted.</param>
        public CarResponse ToResponse(IReadOnlyDictionary<long, RentalStatus> derived) => new(
            Id,
            RegistrationNumber,
            MakeId,
            Make,
            ModelId,
            Model,
            CategoryId,
            Category,
            Transmission,
            Drivetrain,
            FuelType,
            Seats,
            Mileage,
            Status,
            FleetCarStatuses.Resolve(Status, derived.TryGetValue(Id, out var rental) ? rental : null),
            UnavailableReason,
            CarPhotoStorage.ToUrl(PhotoPath),
            Equipment);
    }
}
