using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Deletes a category that no car or reservation references. Otherwise returns 409
/// <see cref="Errors.Catalog.CategoryInUse"/>.
/// </summary>
internal static class DeleteCategory
{
    /// <summary>
    /// Foreign keys from cars and reservations become <see cref="Errors.Catalog.CategoryInUse"/>.
    /// </summary>
    private static readonly DatabaseErrorMap InUseMap = new DatabaseErrorMap()
        .OnConstraint("fk_cars_categories_category_id", Errors.Catalog.CategoryInUse)
        .OnConstraint("fk_reservations_categories_category_id", Errors.Catalog.CategoryInUse);

    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:long}", HandleAsync)
            .WithName("DeleteCategory")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(Errors.Catalog.CategoryNotFound, Errors.Catalog.CategoryInUse);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await CategoryQueries.FindTrackedAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        dbContext.Categories.Remove(found.Value);

        var saved = await dbContext.TrySaveChangesAsync(InUseMap, cancellationToken);

        return saved.ToResult(_ => TypedResults.NoContent());
    }
}
