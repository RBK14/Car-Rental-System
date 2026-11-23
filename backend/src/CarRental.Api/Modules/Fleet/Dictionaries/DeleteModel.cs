using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Deletes a model that no car references. Otherwise returns 409
/// <see cref="Errors.Fleet.DictionaryItemInUse"/>.
/// </summary>
internal static class DeleteModel
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/models/{id:long}", HandleAsync)
            .WithName("DeleteModel")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(Errors.Fleet.ModelNotFound, Errors.Fleet.DictionaryItemInUse);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await DictionaryQueries.FindTrackedModelAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        dbContext.Models.Remove(found.Value);

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.ModelInUse, cancellationToken);

        return saved.ToResult(_ => TypedResults.NoContent());
    }
}
