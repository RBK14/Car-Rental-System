using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Category administration: browsing, creating, renaming, changing the daily rate and deleting unused categories.
/// Mapped into the admin route group, whose policy authorizes every endpoint here.
/// </summary>
/// <remarks>
/// Changing the daily rate affects only new reservations; existing ones keep the rate stored at creation (RB-07).
/// Deletion is blocked by the foreign keys from cars and reservations; the database maps those to
/// <see cref="Errors.Catalog.CategoryInUse"/>.
/// </remarks>
internal static class CategoryEndpoints
{
    private const string GetCategoryName = "GetCategory";

    private static readonly SortMap<Category> CategorySorts = new SortMap<Category>(category => category.Id)
        .Add("name", category => category.Name)
        .Add("dailyRate", category => category.DailyRate)
        .Default("name");

    /// <summary>
    /// Unique name collisions (case-insensitive index <c>ix_categories_name</c>) become
    /// <see cref="Errors.Catalog.CategoryNameTaken"/>.
    /// </summary>
    private static readonly DatabaseErrorMap NameTakenMap = new DatabaseErrorMap()
        .OnConstraint("ix_categories_name", Errors.Catalog.CategoryNameTaken);

    /// <summary>
    /// Foreign keys from cars and reservations become <see cref="Errors.Catalog.CategoryInUse"/>.
    /// </summary>
    private static readonly DatabaseErrorMap InUseMap = new DatabaseErrorMap()
        .OnConstraint("fk_cars_categories_category_id", Errors.Catalog.CategoryInUse)
        .OnConstraint("fk_reservations_categories_category_id", Errors.Catalog.CategoryInUse);

    /// <summary>Sort fields of the category list, for <see cref="CategoryListQueryValidator"/>.</summary>
    public static ISortFields Sorts => CategorySorts;

    public static RouteGroupBuilder MapCategoryEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapGet("/", ListCategoriesAsync)
            .WithName("ListCategories")
            .WithValidation<CategoryListQuery>();

        group.MapGet("/{id:long}", GetCategoryAsync)
            .WithName(GetCategoryName)
            .Produces<CategoryResponse>()
            .ProducesErrors(Errors.Catalog.CategoryNotFound);

        group.MapPost("/", CreateCategoryAsync)
            .WithName("CreateCategory")
            .WithValidation<CreateCategoryRequest>()
            .Produces<CategoryResponse>(StatusCodes.Status201Created)
            .ProducesErrors(Errors.Catalog.CategoryNameTaken);

        group.MapPut("/{id:long}", RenameCategoryAsync)
            .WithName("RenameCategory")
            .WithValidation<RenameCategoryRequest>()
            .Produces<CategoryResponse>()
            .ProducesErrors(Errors.Catalog.CategoryNotFound, Errors.Catalog.CategoryNameTaken);

        group.MapPut("/{id:long}/rate", ChangeDailyRateAsync)
            .WithName("ChangeCategoryDailyRate")
            .WithValidation<ChangeDailyRateRequest>()
            .Produces<CategoryResponse>()
            .ProducesErrors(Errors.Catalog.CategoryNotFound);

        group.MapDelete("/{id:long}", DeleteCategoryAsync)
            .WithName("DeleteCategory")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(Errors.Catalog.CategoryNotFound, Errors.Catalog.CategoryInUse);

        return group;
    }

    /// <summary>All categories, paged and sorted (by default by name).</summary>
    private static async Task<Ok<PagedResult<CategoryResponse>>> ListCategoriesAsync(
        [AsParameters] CategoryListQuery query,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var page = await dbContext.Categories.AsNoTracking()
            .ToPagedAsync(query, CategorySorts, cancellationToken);

        return TypedResults.Ok(page.Map(ToResponse));
    }

    private static async Task<IResult> GetCategoryAsync(
        long id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var category = await FindResponseAsync(dbContext, id, cancellationToken);

        return category.ToResult(response => TypedResults.Ok(response));
    }

    /// <summary>Creates a category with its initial daily rate.</summary>
    private static async Task<IResult> CreateCategoryAsync(
        CreateCategoryRequest request,
        AppDbContext dbContext,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var category = new Category(request.Name.Trim(), request.DailyRate!.Value);
        dbContext.Categories.Add(category);

        var saved = await dbContext.TrySaveChangesAsync(NameTakenMap, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetCategoryName, new { id = category.Id }),
            ToResponse(category));
    }

    /// <summary>Changes the display name. Asking for the current name (any casing) succeeds.</summary>
    private static async Task<IResult> RenameCategoryAsync(
        long id,
        RenameCategoryRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await FindTrackedAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.Rename(request.Name.Trim());

        var saved = await dbContext.TrySaveChangesAsync(NameTakenMap, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors.ToProblem();
        }

        return TypedResults.Ok(ToResponse(found.Value));
    }

    /// <summary>
    /// Changes the daily rate for new reservations. Existing reservations keep their stored rate (RB-07).
    /// </summary>
    private static async Task<IResult> ChangeDailyRateAsync(
        long id,
        ChangeDailyRateRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await FindTrackedAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        found.Value.ChangeDailyRate(request.DailyRate!.Value);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(ToResponse(found.Value));
    }

    /// <summary>
    /// Deletes a category that no car or reservation references. Otherwise returns 409
    /// <see cref="Errors.Catalog.CategoryInUse"/>.
    /// </summary>
    private static async Task<IResult> DeleteCategoryAsync(
        long id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var found = await FindTrackedAsync(dbContext, id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors.ToProblem();
        }

        dbContext.Categories.Remove(found.Value);

        var saved = await dbContext.TrySaveChangesAsync(InUseMap, cancellationToken);

        return saved.ToResult(_ => TypedResults.NoContent());
    }

    private static async Task<ErrorOr<CategoryResponse>> FindResponseAsync(
        AppDbContext dbContext,
        long id,
        CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);

        return category is null ? Errors.Catalog.CategoryNotFound : ToResponse(category);
    }

    private static async Task<ErrorOr<Category>> FindTrackedAsync(
        AppDbContext dbContext,
        long id,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.FindAsync([id], cancellationToken) is not { } category)
        {
            return Errors.Catalog.CategoryNotFound;
        }

        return category;
    }

    private static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name, category.DailyRate);
}
