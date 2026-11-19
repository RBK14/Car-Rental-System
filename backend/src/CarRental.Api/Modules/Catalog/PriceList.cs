using CarRental.Api.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Catalog;

/// <summary>
/// <see cref="IPriceList"/> backed by the categories table of the Catalog module.
/// </summary>
internal sealed class PriceList(AppDbContext dbContext) : IPriceList
{
    public IQueryable<PriceListCategory> Categories =>
        dbContext.Categories.AsNoTracking()
            .Select(category => new PriceListCategory
            {
                Id = category.Id,
                Name = category.Name,
                DailyRate = category.DailyRate,
            });
}
