using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;

using ErrorOr;

namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// Shared reads for the fleet lookup write endpoints.
/// </summary>
internal static class LookupQueries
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

    public static MakeResponse ToResponse(Make make) => new(make.Id, make.Name);

    public static ModelResponse ToResponse(Model model) => new(model.Id, model.MakeId, model.Name);

    public static EquipmentResponse ToResponse(Equipment equipment) => new(equipment.Id, equipment.Name);
}
