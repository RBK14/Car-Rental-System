using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Deletes an equipment item that no car references. Otherwise returns 409
/// <see cref="Errors.Fleet.DictionaryItemInUse"/>.
/// </summary>
internal static class DeleteEquipment
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/equipment/{id:long}", HandleAsync)
            .WithName("DeleteEquipment")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(Errors.Fleet.EquipmentNotFound, Errors.Fleet.DictionaryItemInUse);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await DictionaryQueries.FindTrackedEquipmentAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        dbContext.Equipment.Remove(found.Value);

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.EquipmentInUse, cancellationToken);

        return saved.ToResult(_ => TypedResults.NoContent());
    }
}
