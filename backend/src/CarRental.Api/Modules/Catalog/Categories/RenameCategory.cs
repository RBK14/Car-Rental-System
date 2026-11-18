using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>Changes the display name. Asking for the current name (any casing) succeeds.</summary>
internal static class RenameCategory
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:long}", HandleAsync)
            .WithName("RenameCategory")
            .WithValidation<RenameCategoryRequest>()
            .Produces<CategoryResponse>()
            .ProducesErrors(Errors.Catalog.CategoryNotFound, Errors.Catalog.CategoryNameTaken);

    private static async Task<IResult> HandleAsync(
        long id,
        RenameCategoryRequest request,
        AppDbContext dbContext,
        ICarCatalog carCatalog,
        CancellationToken cancellationToken)
    {
        var found = await CategoryQueries.FindTrackedAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.Rename(request.Name.Trim());

        var saved = await dbContext.TrySaveChangesAsync(CategorySaveErrors.NameTaken, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        var carCount = await CategoryQueries.CarCountAsync(carCatalog, id, cancellationToken);
        return TypedResults.Ok(CategoryQueries.ToResponse(found.Value, carCount));
    }
}
