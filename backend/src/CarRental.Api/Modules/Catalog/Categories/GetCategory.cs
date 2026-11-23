using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Catalog.Categories;

internal static class GetCategory
{
    public const string Name = "GetCategory";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName(Name)
            .Produces<CategoryResponse>()
            .ProducesErrors(Errors.Catalog.CategoryNotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        ICarCatalog carCatalog,
        CancellationToken cancellationToken)
    {
        var category = await CategoryQueries.FindResponseAsync(dbContext, carCatalog, id, cancellationToken);

        return category.ToResult(response => TypedResults.Ok(response));
    }
}
