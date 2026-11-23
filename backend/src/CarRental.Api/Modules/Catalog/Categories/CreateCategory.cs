using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>Creates a category with its initial daily rate.</summary>
internal static class CreateCategory
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync)
            .WithName("CreateCategory")
            .WithValidation<CreateCategoryRequest>()
            .Produces<CategoryResponse>(StatusCodes.Status201Created)
            .ProducesErrors(Errors.Catalog.CategoryNameTaken);

    private static async Task<IResult> HandleAsync(
        CreateCategoryRequest request,
        AppDbContext dbContext,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var category = new Category(request.Name.Trim(), request.DailyRate!.Value);
        dbContext.Categories.Add(category);

        var saved = await dbContext.TrySaveChangesAsync(CategorySaveErrors.NameTaken, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetCategory.Name, new { id = category.Id }),
            CategoryQueries.ToResponse(category, carCount: 0));
    }
}
