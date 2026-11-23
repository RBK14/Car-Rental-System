using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>Changes the display name of an equipment item. Asking for the current name (any casing) succeeds.</summary>
internal static class RenameEquipment
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/equipment/{id:long}", HandleAsync)
            .WithName("RenameEquipment")
            .WithValidation<DictionaryNameRequest>()
            .Produces<EquipmentResponse>()
            .ProducesErrors(Errors.Fleet.EquipmentNotFound, Errors.Fleet.EquipmentNameTaken);

    private static async Task<IResult> HandleAsync(
        long id,
        DictionaryNameRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await DictionaryQueries.FindTrackedEquipmentAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.Rename(request.Name.Trim());

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.EquipmentNameTaken, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var carCount = await DictionaryQueries.CarCountByEquipmentAsync(dbContext, id, cancellationToken);
        return TypedResults.Ok(DictionaryQueries.ToResponse(found.Value, carCount));
    }
}
