using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>Creates a car model of an existing make.</summary>
internal static class CreateModel
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/models", HandleAsync)
            .WithName("CreateModel")
            .WithValidation<CreateModelRequest>()
            .Produces<ModelResponse>(StatusCodes.Status201Created)
            .ProducesErrors(Errors.Fleet.UnknownMake, Errors.Fleet.ModelNameTaken);

    private static async Task<IResult> HandleAsync(
        CreateModelRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        // The validator has rejected a missing make id.
        var model = new Model(request.MakeId!.Value, request.Name.Trim());
        dbContext.Models.Add(model);

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.ModelSave, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Created((string?)null, DictionaryQueries.ToResponse(model, carCount: 0));
    }
}
