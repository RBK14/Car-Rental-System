using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// Read-only lookups for the car form: makes, models and equipment. Mapped into the staff route group, whose policy
/// authorizes every endpoint here. The lists are short, so they are returned whole, in alphabetical order.
/// </summary>
internal static class LookupEndpoints
{
    public static RouteGroupBuilder MapFleetLookupEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapGet("/makes", ListMakesAsync)
            .WithName("ListMakes");

        group.MapGet("/models", ListModelsAsync)
            .WithName("ListModels");

        group.MapGet("/equipment", ListEquipmentAsync)
            .WithName("ListEquipment");

        return group;
    }

    private static async Task<Ok<List<MakeResponse>>> ListMakesAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await dbContext.Makes
            .AsNoTracking()
            .OrderBy(make => make.Name)
            .Select(make => new MakeResponse(make.Id, make.Name))
            .ToListAsync(cancellationToken));

    /// <summary>
    /// Models of all makes, or of one make when <paramref name="makeId"/> is given; an unknown make has no models.
    /// </summary>
    private static async Task<Ok<List<ModelResponse>>> ListModelsAsync(
        long? makeId,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var models = dbContext.Models.AsNoTracking();
        if (makeId is { } id)
        {
            models = models.Where(model => model.MakeId == id);
        }

        return TypedResults.Ok(await models
            .OrderBy(model => model.Name)
            .ThenBy(model => model.Id)
            .Select(model => new ModelResponse(model.Id, model.MakeId, model.Name))
            .ToListAsync(cancellationToken));
    }

    private static async Task<Ok<List<EquipmentResponse>>> ListEquipmentAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await dbContext.Equipment
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .Select(item => new EquipmentResponse(item.Id, item.Name))
            .ToListAsync(cancellationToken));
}
