using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

internal static class ListMakes
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/makes", HandleAsync)
            .WithName("ListMakes");

    private static async Task<Ok<List<MakeResponse>>> HandleAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await dbContext.Makes
            .AsNoTracking()
            .OrderBy(make => make.Name)
            .Select(make => new MakeResponse(
                make.Id,
                make.Name,
                dbContext.Models.Count(model => model.MakeId == make.Id)))
            .ToListAsync(cancellationToken));
}
