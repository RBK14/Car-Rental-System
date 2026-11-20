using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>Creates a car make.</summary>
internal static class CreateMake
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/makes", HandleAsync)
            .WithName("CreateMake")
            .WithValidation<DictionaryNameRequest>()
            .Produces<MakeResponse>(StatusCodes.Status201Created)
            .ProducesErrors(Errors.Fleet.MakeNameTaken);

    private static async Task<IResult> HandleAsync(
        DictionaryNameRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var make = new Make(request.Name.Trim());
        dbContext.Makes.Add(make);

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.MakeNameTaken, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Created((string?)null, DictionaryQueries.ToResponse(make, modelCount: 0));
    }
}
