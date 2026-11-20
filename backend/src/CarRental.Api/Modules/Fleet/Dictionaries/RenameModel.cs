using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Changes the display name of a model. The make is fixed at creation. Asking for the current name (any casing)
/// succeeds.
/// </summary>
internal static class RenameModel
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/models/{id:long}", HandleAsync)
            .WithName("RenameModel")
            .WithValidation<DictionaryNameRequest>()
            .Produces<ModelResponse>()
            .ProducesErrors(Errors.Fleet.ModelNotFound, Errors.Fleet.ModelNameTaken);

    private static async Task<IResult> HandleAsync(
        long id,
        DictionaryNameRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await DictionaryQueries.FindTrackedModelAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.Rename(request.Name.Trim());

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.ModelSave, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var carCount = await DictionaryQueries.CarCountByModelAsync(dbContext, id, cancellationToken);
        return TypedResults.Ok(DictionaryQueries.ToResponse(found.Value, carCount));
    }
}
