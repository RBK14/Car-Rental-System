using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>Changes the display name of a make. Asking for the current name (any casing) succeeds.</summary>
internal static class RenameMake
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/makes/{id:long}", HandleAsync)
            .WithName("RenameMake")
            .WithValidation<LookupNameRequest>()
            .Produces<MakeResponse>()
            .ProducesErrors(Errors.Fleet.MakeNotFound, Errors.Fleet.MakeNameTaken);

    private static async Task<IResult> HandleAsync(
        long id,
        LookupNameRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await LookupQueries.FindTrackedMakeAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.Rename(request.Name.Trim());

        var saved = await dbContext.TrySaveChangesAsync(LookupSaveErrors.MakeNameTaken, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Ok(LookupQueries.ToResponse(found.Value));
    }
}
