using CarRental.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

internal static class ListEquipment
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/equipment", HandleAsync)
            .WithName("ListEquipment");

    private static async Task<Ok<List<EquipmentResponse>>> HandleAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await dbContext.Equipment
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .Select(item => new EquipmentResponse(
                item.Id,
                item.Name,
                dbContext.Cars.Count(car => car.Equipment.Any(equipment => equipment.Id == item.Id))))
            .ToListAsync(cancellationToken));
}
