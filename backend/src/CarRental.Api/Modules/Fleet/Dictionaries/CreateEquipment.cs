using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>Creates an equipment item.</summary>
internal static class CreateEquipment
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/equipment", HandleAsync)
            .WithName("CreateEquipment")
            .WithValidation<DictionaryNameRequest>()
            .Produces<EquipmentResponse>(StatusCodes.Status201Created)
            .ProducesErrors(Errors.Fleet.EquipmentNameTaken);

    private static async Task<IResult> HandleAsync(
        DictionaryNameRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var equipment = new Equipment(request.Name.Trim());
        dbContext.Equipment.Add(equipment);

        var saved = await dbContext.TrySaveChangesAsync(DictionarySaveErrors.EquipmentNameTaken, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Created((string?)null, DictionaryQueries.ToResponse(equipment, carCount: 0));
    }
}
