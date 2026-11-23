using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>Changes the display name of a make. Asking for the current name (any casing) succeeds.</summary>
internal static class RenameMake
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/makes/{id:long}", HandleAsync)
            .WithName("RenameMake")
            .WithValidation<DictionaryNameRequest>()
            .Produces<MakeResponse>()
            .ProducesErrors(Errors.Fleet.MakeNotFound, Errors.Fleet.MakeNameTaken);

    private static async Task<IResult> HandleAsync(
        long id,
        DictionaryNameRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await DictionaryQueries.FindTrackedMakeAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.Rename(request.Name.Trim());

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.MakeNameTaken, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var modelCount = await DictionaryQueries.ModelCountAsync(dbContext, id, cancellationToken);
        return TypedResults.Ok(DictionaryQueries.ToResponse(found.Value, modelCount));
    }
}
