using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Photos;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// Public read-only interface of the Fleet module: cars with their make, model, category, the daily rate of the
/// category and equipment. Catalog (the offer) and Reservations use it instead of reading fleet tables.
/// </summary>
internal interface ICarCatalog
{
    /// <summary>
    /// Cars of every status, not tracked. The query is not executed yet, so the caller filters, sorts and pages it in
    /// the database, e.g. <c>Cars.Where(car => car.Status == CarStatus.Available)</c> with a
    /// <c>SortMap&lt;CatalogCar&gt;</c> and <c>ToPagedAsync</c>. Filter and sort by the stored properties only, not by
    /// <see cref="CatalogCar.PhotoUrl"/>.
    /// </summary>
    IQueryable<CatalogCar> Cars { get; }

    /// <summary>The car with the id, or <see langword="null"/> when there is none.</summary>
    Task<CatalogCar?> FindAsync(long carId, CancellationToken cancellationToken);

    /// <summary>
    /// Number of cars in each of the given categories, of every status (including retired). Categories with no cars
    /// are omitted from the result.
    /// </summary>
    Task<IReadOnlyDictionary<long, int>> GetCarCountsByCategoryAsync(
        IReadOnlyCollection<long> categoryIds,
        CancellationToken cancellationToken);
}

/// <summary>
/// A car as other modules see it. A class with settable properties rather than a positional record, so EF Core can
/// translate filtering and sorting by its properties.
/// </summary>
internal sealed class CatalogCar
{
    public long Id { get; init; }

    public string RegistrationNumber { get; init; } = string.Empty;

    public long MakeId { get; init; }

    /// <summary>Name of the make.</summary>
    public string Make { get; init; } = string.Empty;

    public long ModelId { get; init; }

    /// <summary>Name of the model.</summary>
    public string Model { get; init; } = string.Empty;

    public long CategoryId { get; init; }

    /// <summary>Name of the category.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Current daily rate of the category, in PLN.</summary>
    public decimal DailyRate { get; init; }

    public Transmission Transmission { get; init; }

    public Drivetrain Drivetrain { get; init; }

    public FuelType FuelType { get; init; }

    public int Seats { get; init; }

    /// <summary>Mileage in kilometres.</summary>
    public int Mileage { get; init; }

    /// <summary>
    /// Stored status. Whether an available car is free in a period follows from reservations, which Fleet does not know.
    /// </summary>
    public CarStatus Status { get; init; }

    /// <summary>
    /// Why the car is unavailable; set only when <see cref="Status"/> is <see cref="CarStatus.Unavailable"/>.
    /// </summary>
    public string? UnavailableReason { get; init; }

    /// <summary>Path of the photo relative to the media root, or <see langword="null"/> when the car has none.</summary>
    public string? PhotoPath { get; init; }

    /// <summary>URL of the photo, computed from <see cref="PhotoPath"/> after the query.</summary>
    public string? PhotoUrl => CarPhotoStorage.ToUrl(PhotoPath);

    /// <summary>Equipment of the car, in alphabetical order.</summary>
    public IReadOnlyList<CatalogCarEquipment> Equipment { get; init; } = [];
}

/// <summary>
/// An equipment item of a <see cref="CatalogCar"/>.
/// </summary>
/// <param name="Id">Equipment id.</param>
/// <param name="Name">Equipment name.</param>
internal sealed record CatalogCarEquipment(long Id, string Name);
