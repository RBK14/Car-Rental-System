using System.Globalization;
using System.Security.Claims;

using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Photos;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Fleet management for staff: a filterable car list, car details, adding and editing cars and changing their status.
/// Mapped into the staff route group, whose policy authorizes every endpoint here.
/// </summary>
internal static class CarEndpoints
{
    private const string GetCarName = "GetCar";

    private const string ModelIdField = "modelId";

    private const string CategoryIdField = "categoryId";

    private const string EquipmentIdsField = "equipmentIds";

    private const string PhotoFileField = "file";

    /// <summary>
    /// Sort fields of the car list. By default by registration number; the id keeps the order stable.
    /// </summary>
    private static readonly SortMap<CarRow> CarSorts = new SortMap<CarRow>(car => car.Id)
        .Add("registrationNumber", car => car.RegistrationNumber)
        .Add("make", car => car.Make)
        .Add("model", car => car.Model)
        .Add("category", car => car.Category)
        .Add("seats", car => car.Seats)
        .Add("mileage", car => car.Mileage)
        .Default("registrationNumber");

    /// <summary>
    /// Database failures a valid request can still hit: a registration number taken by a concurrent request (or by
    /// another car), a lookup row deleted after it was checked, reservations that pin the category and transmission of
    /// the car (composite foreign key from <c>reservations</c>) and a concurrent change of the same car.
    /// </summary>
    private static readonly DatabaseErrorMap SaveErrors = new DatabaseErrorMap()
        .OnConstraint("ix_cars_registration_number", Errors.Fleet.DuplicateRegistration)
        .OnConstraint("fk_cars_models_model_id", AtField(Errors.Fleet.UnknownModel, ModelIdField))
        .OnConstraint("fk_cars_categories_category_id", AtField(Errors.Fleet.UnknownCategory, CategoryIdField))
        .OnConstraint("fk_car_equipment_equipment_equipment_id", AtField(Errors.Fleet.UnknownEquipment, EquipmentIdsField))
        .OnConstraint("fk_reservations_cars_car_category_transmission", Errors.Fleet.CarHasReservations)
        .OnConcurrencyConflict(Errors.Fleet.ConcurrentModification);

    /// <summary>Sort fields of the car list, for <see cref="CarListQueryValidator"/>.</summary>
    public static ISortFields Sorts => CarSorts;

    public static RouteGroupBuilder MapCarEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapGet("/", ListCarsAsync)
            .WithName("ListCars")
            .WithValidation<CarListQuery>();

        group.MapGet("/{id:long}", GetCarAsync)
            .WithName(GetCarName)
            .Produces<CarResponse>()
            .ProducesErrors(Errors.Fleet.CarNotFound);

        group.MapPost("/", CreateCarAsync)
            .WithName("CreateCar")
            .WithValidation<SaveCarRequest>()
            .Produces<CarResponse>(StatusCodes.Status201Created)
            .ProducesErrors(
                Errors.Fleet.UnknownModel,
                Errors.Fleet.UnknownCategory,
                Errors.Fleet.UnknownEquipment,
                Errors.Fleet.DuplicateRegistration);

        group.MapPut("/{id:long}", UpdateCarAsync)
            .WithName("UpdateCar")
            .WithValidation<SaveCarRequest>()
            .Produces<CarResponse>()
            .ProducesErrors(
                Errors.Fleet.CarNotFound,
                Errors.Fleet.UnknownModel,
                Errors.Fleet.UnknownCategory,
                Errors.Fleet.UnknownEquipment,
                Errors.Fleet.DuplicateRegistration,
                Errors.Fleet.CarHasReservations,
                Errors.Fleet.ConcurrentModification);

        group.MapPut("/{id:long}/status", ChangeCarStatusAsync)
            .WithName("ChangeCarStatus")
            .WithValidation<ChangeCarStatusRequest>()
            .Produces<CarResponse>()
            .ProducesErrors(Errors.Fleet.CarNotFound, Errors.Fleet.ConcurrentModification);

        // Form endpoints ask for an antiforgery token by default. The API has none: the session cookie is
        // SameSite=Strict, so other sites cannot post this form with the user's session.
        group.MapPost("/{id:long}/photo", UploadCarPhotoAsync)
            .WithName("UploadCarPhoto")
            .DisableAntiforgery()
            .Produces<CarResponse>()
            .ProducesErrors(
                Errors.Fleet.CarNotFound,
                Errors.Fleet.PhotoRequired,
                Errors.Fleet.PhotoTooLarge,
                Errors.Fleet.UnsupportedPhotoType,
                Errors.Fleet.ConcurrentModification);

        return group;
    }

    /// <summary>
    /// Cars of every status, optionally filtered by a search phrase (registration number, make or model,
    /// case-insensitive), status, category, make, model, transmission and fuel type.
    /// </summary>
    private static async Task<Ok<PagedResult<CarResponse>>> ListCarsAsync(
        [AsParameters] CarListQuery query,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var cars = Filter(dbContext.Cars.AsNoTracking(), query);

        var page = await ToRows(cars, dbContext).ToPagedAsync(query, CarSorts, cancellationToken);

        return TypedResults.Ok(page.Map(row => row.ToResponse()));
    }

    private static async Task<IResult> GetCarAsync(long id, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var car = await FindCarAsync(dbContext, id, cancellationToken);

        return car.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>
    /// Adds a car with the <c>Available</c> status.
    /// </summary>
    private static async Task<IResult> CreateCarAsync(
        SaveCarRequest request,
        AppDbContext dbContext,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var equipment = await FindEquipmentAsync(dbContext, request, cancellationToken);
        if (equipment.IsError)
        {
            return equipment.Errors.ToProblem();
        }

        // The validator has rejected missing enums.
        var car = new Car(
            RegistrationNumber.Normalize(request.RegistrationNumber),
            request.ModelId,
            request.CategoryId,
            request.Transmission!.Value,
            request.Drivetrain!.Value,
            request.FuelType!.Value,
            request.Seats,
            request.Mileage);
        car.ReplaceEquipment(equipment.Value);
        dbContext.Cars.Add(car);

        var saved = await dbContext.TrySaveChangesAsync(SaveErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var created = await FindCarAsync(dbContext, car.Id, cancellationToken);

        return created.ToResult(response => TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetCarName, new { id = car.Id }),
            response));
    }

    /// <summary>
    /// Replaces the data and the equipment of a car; the status and the photo stay as they are. The category and
    /// transmission of a car that has reservations cannot be changed, because reservations guarantee them.
    /// </summary>
    private static async Task<IResult> UpdateCarAsync(
        long id,
        SaveCarRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var car = await dbContext.Cars
            .Include(existing => existing.Equipment)
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (car is null)
        {
            return ToProblem(Errors.Fleet.CarNotFound);
        }

        var equipment = await FindEquipmentAsync(dbContext, request, cancellationToken);
        if (equipment.IsError)
        {
            return equipment.Errors.ToProblem();
        }

        car.Update(
            RegistrationNumber.Normalize(request.RegistrationNumber),
            request.ModelId,
            request.CategoryId,
            request.Transmission!.Value,
            request.Drivetrain!.Value,
            request.FuelType!.Value,
            request.Seats,
            request.Mileage);
        car.ReplaceEquipment(equipment.Value);

        var saved = await dbContext.TrySaveChangesAsync(SaveErrors, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var updated = await FindCarAsync(dbContext, id, cancellationToken);

        return updated.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>
    /// Sets the stored status of a car and records the change with the signed-in user in the status history.
    /// Any status can follow any other; asking for the status the car already has changes nothing and succeeds.
    /// </summary>
    private static async Task<IResult> ChangeCarStatusAsync(
        long id,
        ChangeCarStatusRequest request,
        ClaimsPrincipal principal,
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var changed = await CarStatusChange.ApplyAsync(
            dbContext,
            id,
            request.Status!.Value,
            request.Reason,
            CurrentUserId(principal),
            timeProvider.GetUtcNow(),
            cancellationToken);
        if (changed.IsError)
        {
            return changed.Errors.ToProblem();
        }

        var car = await FindCarAsync(dbContext, id, cancellationToken);

        return car.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>
    /// Sets the photo of a car from the <c>file</c> field of a <c>multipart/form-data</c> request (JPEG, PNG or WebP,
    /// recognized by content). The file is stored first and the previous photo is deleted only after the car is saved,
    /// so a failed request leaves the car with the photo it had.
    /// </summary>
    private static async Task<IResult> UploadCarPhotoAsync(
        long id,
        IFormFile? file,
        AppDbContext dbContext,
        CarPhotoStorage photoStorage,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Cars.FindAsync([id], cancellationToken) is not { } car)
        {
            return ToProblem(Errors.Fleet.CarNotFound);
        }

        var stored = await photoStorage.SaveAsync(id, file, cancellationToken);
        if (stored.IsError)
        {
            return ToProblem(AtField(stored.FirstError, PhotoFileField));
        }

        var previousPhoto = car.PhotoPath;
        car.SetPhoto(stored.Value);

        var saved = await dbContext.TrySaveChangesAsync(SaveErrors, cancellationToken);
        if (saved.IsError)
        {
            photoStorage.Delete(stored.Value);

            return saved.Errors.ToProblem();
        }

        photoStorage.Delete(previousPhoto);

        var updated = await FindCarAsync(dbContext, id, cancellationToken);

        return updated.ToResult(response => TypedResults.Ok(response));
    }

    private static IQueryable<Car> Filter(IQueryable<Car> cars, CarListQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = LikePattern.Contains(query.Search);
            cars = cars.Where(car =>
                EF.Functions.ILike(car.RegistrationNumber, pattern, LikePattern.EscapeCharacter)
                || EF.Functions.ILike(car.Model.Name, pattern, LikePattern.EscapeCharacter)
                || EF.Functions.ILike(car.Model.Make.Name, pattern, LikePattern.EscapeCharacter));
        }

        if (query.Status is { } status)
        {
            cars = cars.Where(car => car.Status == status);
        }

        if (query.CategoryId is { } categoryId)
        {
            cars = cars.Where(car => car.CategoryId == categoryId);
        }

        if (query.MakeId is { } makeId)
        {
            cars = cars.Where(car => car.Model.MakeId == makeId);
        }

        if (query.ModelId is { } modelId)
        {
            cars = cars.Where(car => car.ModelId == modelId);
        }

        if (query.Transmission is { } transmission)
        {
            cars = cars.Where(car => car.Transmission == transmission);
        }

        if (query.FuelType is { } fuelType)
        {
            cars = cars.Where(car => car.FuelType == fuelType);
        }

        return cars;
    }

    /// <summary>
    /// Checks that the model, category and equipment of the request exist and returns the equipment to assign.
    /// All missing references are reported together, each at its request field.
    /// </summary>
    private static async Task<ErrorOr<List<Equipment>>> FindEquipmentAsync(
        AppDbContext dbContext,
        SaveCarRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();

        if (!await dbContext.Models.AnyAsync(model => model.Id == request.ModelId, cancellationToken))
        {
            errors.Add(AtField(Errors.Fleet.UnknownModel, ModelIdField));
        }

        if (!await dbContext.Categories.AnyAsync(category => category.Id == request.CategoryId, cancellationToken))
        {
            errors.Add(AtField(Errors.Fleet.UnknownCategory, CategoryIdField));
        }

        var equipmentIds = (request.EquipmentIds ?? []).Distinct().ToList();
        var equipment = equipmentIds.Count == 0
            ? []
            : await dbContext.Equipment.Where(item => equipmentIds.Contains(item.Id)).ToListAsync(cancellationToken);
        if (equipment.Count != equipmentIds.Count)
        {
            errors.Add(AtField(Errors.Fleet.UnknownEquipment, EquipmentIdsField));
        }

        return errors.Count > 0 ? errors : equipment;
    }

    private static async Task<ErrorOr<CarResponse>> FindCarAsync(
        AppDbContext dbContext,
        long id,
        CancellationToken cancellationToken)
    {
        var row = await ToRows(dbContext.Cars.AsNoTracking().Where(car => car.Id == id), dbContext)
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? Errors.Fleet.CarNotFound : row.ToResponse();
    }

    /// <summary>
    /// Projects cars to the columns of the response, with the make and model names and the name of the category,
    /// which belongs to the Catalog module and is joined by its id.
    /// </summary>
    private static IQueryable<CarRow> ToRows(IQueryable<Car> cars, AppDbContext dbContext) =>
        from car in cars
        join category in dbContext.Categories on car.CategoryId equals category.Id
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
    /// Id of the signed-in user. The staff policy admits authenticated users only, so a missing or malformed id claim
    /// is a bug; it throws rather than record a status change without its author.
    /// </summary>
    private static long CurrentUserId(ClaimsPrincipal principal) =>
        long.TryParse(
            principal.FindFirstValue(ClaimTypes.NameIdentifier),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var id)
            ? id
            : throw new InvalidOperationException("The signed-in user has no valid user id claim.");

    /// <summary>Copy of a catalogue validation error that names the request field it refers to.</summary>
    private static Error AtField(Error error, string field) => Error.Validation(
        error.Code,
        error.Description,
        new Dictionary<string, object> { [ErrorOrResultExtensions.FieldMetadataKey] = field });

    private static IResult ToProblem(Error error) => new List<Error> { error }.ToProblem();

    /// <summary>
    /// Database projection of a car. A class with settable properties rather than <see cref="CarResponse"/>, so EF
    /// Core can translate sorting by its properties.
    /// </summary>
    private sealed class CarRow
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

        public CarResponse ToResponse() => new(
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
            UnavailableReason,
            CarPhotoStorage.ToUrl(PhotoPath),
            Equipment);
    }
}
