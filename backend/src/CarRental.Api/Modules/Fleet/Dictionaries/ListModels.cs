using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

internal static class ListModels
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/models", HandleAsync)
            .WithName("ListModels");

    /// <summary>
    /// Models of all makes, or of one make when <paramref name="makeId"/> is given; an unknown make has no models.
    /// </summary>
    private static async Task<Ok<List<ModelResponse>>> HandleAsync(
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
            .Select(model => new ModelResponse(
                model.Id,
                model.MakeId,
                model.Name,
                dbContext.Cars.Count(car => car.ModelId == model.Id)))
            .ToListAsync(cancellationToken));
    }
}
