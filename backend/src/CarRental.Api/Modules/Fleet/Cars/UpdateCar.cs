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
/// Replaces the data and the equipment of a car; the status and the photo stay as they are. The category and
/// transmission of a car that has reservations cannot be changed, because reservations guarantee them.
/// </summary>
internal static class UpdateCar
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:long}", HandleAsync)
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

    private static async Task<IResult> HandleAsync(
        long id,
        SaveCarRequest request,
        AppDbContext dbContext,
        IPriceList priceList,
        IRentalStatus rentalStatus,
        CancellationToken cancellationToken)
    {
        var car = await dbContext.Cars
            .Include(existing => existing.Equipment)
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (car is null)
        {
            return Errors.Fleet.CarNotFound.ToProblem();
        }

        var equipment = await SaveCarReferences.FindEquipmentAsync(dbContext, priceList, request, cancellationToken);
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

        var saved = await dbContext.TrySaveChangesAsync(CarSaveErrors.Map, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var updated = await CarQueries.FindAsync(dbContext, priceList, rentalStatus, id, cancellationToken);

        return updated.ToResult(response => TypedResults.Ok(response));
    }
}
