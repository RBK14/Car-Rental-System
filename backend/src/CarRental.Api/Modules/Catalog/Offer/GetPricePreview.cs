using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Price of renting a car of the category for the period [from, to) at the current daily rate (RB-06/07): the number of
/// started days, the rate and the total. Public; the search page and the administrator's price list calculator use it.
/// </summary>
internal static class GetPricePreview
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/price", HandleAsync)
            .WithName("GetPricePreview")
            .Produces<PricePreviewResponse>()
            .ProducesErrors(Errors.Catalog.CategoryNotFound)
            .WithValidation<GetPricePreviewQuery>();

    private static async Task<IResult> HandleAsync(
        [AsParameters] GetPricePreviewQuery query,
        AppDbContext dbContext,
        ICarAvailability availability,
        CancellationToken cancellationToken)
    {
        // The validator has checked the category id and RB-02.
        var categoryId = query.CategoryId!.Value;
        var from = query.From!.Value;
        var to = query.To!.Value;

        var dailyRate = await dbContext.Categories.AsNoTracking()
            .Where(category => category.Id == categoryId)
            .Select(category => (decimal?)category.DailyRate)
            .SingleOrDefaultAsync(cancellationToken);

        if (dailyRate is not { } rate)
        {
            return Errors.Catalog.CategoryNotFound.ToProblem();
        }

        // Days come from the pricing rules of Reservations, so the preview matches the price of a reservation.
        var days = availability.GetRentalDays(from, to);

        return TypedResults.Ok(new PricePreviewResponse(days, rate, rate * days));
    }
}
