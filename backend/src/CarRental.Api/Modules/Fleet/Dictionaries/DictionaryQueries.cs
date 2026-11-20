using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Shared reads for the fleet dictionary write endpoints.
/// </summary>
internal static class DictionaryQueries
{
    public static async Task<ErrorOr<Make>> FindTrackedMakeAsync(
        AppDbContext dbContext,
        long id,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Makes.FindAsync([id], cancellationToken) is not { } make)
        {
            return Errors.Fleet.MakeNotFound;
        }

        return make;
    }

    public static async Task<ErrorOr<Model>> FindTrackedModelAsync(
        AppDbContext dbContext,
        long id,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Models.FindAsync([id], cancellationToken) is not { } model)
        {
            return Errors.Fleet.ModelNotFound;
        }

        return model;
    }

    public static async Task<ErrorOr<Equipment>> FindTrackedEquipmentAsync(
        AppDbContext dbContext,
        long id,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Equipment.FindAsync([id], cancellationToken) is not { } equipment)
        {
            return Errors.Fleet.EquipmentNotFound;
        }

        return equipment;
    }

    public static Task<int> ModelCountAsync(
        AppDbContext dbContext,
        long makeId,
        CancellationToken cancellationToken) =>
        dbContext.Models.CountAsync(model => model.MakeId == makeId, cancellationToken);

    public static Task<int> CarCountByModelAsync(
        AppDbContext dbContext,
        long modelId,
        CancellationToken cancellationToken) =>
        dbContext.Cars.CountAsync(car => car.ModelId == modelId, cancellationToken);

    public static Task<int> CarCountByEquipmentAsync(
        AppDbContext dbContext,
        long equipmentId,
        CancellationToken cancellationToken) =>
        dbContext.Cars.CountAsync(car => car.Equipment.Any(item => item.Id == equipmentId), cancellationToken);

    public static MakeResponse ToResponse(Make make, int modelCount) =>
        new(make.Id, make.Name, modelCount);

    public static ModelResponse ToResponse(Model model, int carCount) =>
        new(model.Id, model.MakeId, model.Name, carCount);

    public static EquipmentResponse ToResponse(Equipment equipment, int carCount) =>
        new(equipment.Id, equipment.Name, carCount);
}
