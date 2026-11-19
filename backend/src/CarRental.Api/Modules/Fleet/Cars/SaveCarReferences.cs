using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Checks that the model, category and equipment of a save-car request exist and returns the equipment to assign.
/// </summary>
internal static class SaveCarReferences
{
    /// <summary>
    /// All missing references are reported together, each at its request field.
    /// </summary>
    public static async Task<ErrorOr<List<Equipment>>> FindEquipmentAsync(
        AppDbContext dbContext,
        IPriceList priceList,
        SaveCarRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();

        if (!await dbContext.Models.AnyAsync(model => model.Id == request.ModelId, cancellationToken))
        {
            errors.Add(Errors.Fleet.UnknownModel.AtField(CarSaveErrors.ModelIdField));
        }

        if (!await priceList.Categories.AnyAsync(category => category.Id == request.CategoryId, cancellationToken))
        {
            errors.Add(Errors.Fleet.UnknownCategory.AtField(CarSaveErrors.CategoryIdField));
        }

        var equipmentIds = (request.EquipmentIds ?? []).Distinct().ToList();
        var equipment = equipmentIds.Count == 0
            ? []
            : await dbContext.Equipment.Where(item => equipmentIds.Contains(item.Id)).ToListAsync(cancellationToken);
        if (equipment.Count != equipmentIds.Count)
        {
            errors.Add(Errors.Fleet.UnknownEquipment.AtField(CarSaveErrors.EquipmentIdsField));
        }

        return errors.Count > 0 ? errors : equipment;
    }
}
