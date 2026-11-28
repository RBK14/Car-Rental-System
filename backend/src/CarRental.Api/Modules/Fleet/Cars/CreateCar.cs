using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Adds a car with the <c>Available</c> status.
/// </summary>
internal static class CreateCar
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync)
            .WithName("CreateCar")
            .WithValidation<SaveCarRequest>()
            .Produces<CarResponse>(StatusCodes.Status201Created)
            .ProducesErrors(
                Errors.Fleet.UnknownModel,
                Errors.Fleet.UnknownCategory,
                Errors.Fleet.UnknownEquipment,
                Errors.Fleet.DuplicateRegistration);

    private static async Task<IResult> HandleAsync(
        SaveCarRequest request,
        AppDbContext dbContext,
        IPriceList priceList,
        IRentalStatus rentalStatus,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var equipment = await SaveCarReferences.FindEquipmentAsync(dbContext, priceList, request, cancellationToken);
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

        var saved = await dbContext.TrySaveChangesAsync(CarSaveErrors.Map, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var created = await CarQueries.FindAsync(dbContext, priceList, rentalStatus, car.Id, cancellationToken);

        return created.ToResult(response => TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetCar.Name, new { id = car.Id }),
            response));
    }
}
