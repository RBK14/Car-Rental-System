using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Deletes a make that has no models. Otherwise returns 409
/// <see cref="Errors.Fleet.DictionaryItemInUse"/>.
/// </summary>
internal static class DeleteMake
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/makes/{id:long}", HandleAsync)
            .WithName("DeleteMake")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(Errors.Fleet.MakeNotFound, Errors.Fleet.DictionaryItemInUse);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await DictionaryQueries.FindTrackedMakeAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        dbContext.Makes.Remove(found.Value);

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.MakeInUse, cancellationToken);

        return saved.ToResult(_ => TypedResults.NoContent());
    }
}
