using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Changes the daily rate for new reservations. Existing reservations keep their stored rate (RB-07).
/// </summary>
internal static class ChangeCategoryDailyRate
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:long}/rate", HandleAsync)
            .WithName("ChangeCategoryDailyRate")
            .WithValidation<ChangeDailyRateRequest>()
            .Produces<CategoryResponse>()
            .ProducesErrors(Errors.Catalog.CategoryNotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        ChangeDailyRateRequest request,
        AppDbContext dbContext,
        ICarCatalog carCatalog,
        CancellationToken cancellationToken)
    {
        var found = await CategoryQueries.FindTrackedAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.ChangeDailyRate(request.DailyRate!.Value);
        await dbContext.SaveChangesAsync(cancellationToken);

        var carCount = await CategoryQueries.CarCountAsync(carCatalog, id, cancellationToken);
        return TypedResults.Ok(CategoryQueries.ToResponse(found.Value, carCount));
    }
}
