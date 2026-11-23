using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// <see cref="ICarCatalog"/> backed by the fleet tables, joined with the categories of the Catalog module through
/// <see cref="IPriceList"/>.
/// </summary>
internal sealed class CarCatalog(AppDbContext dbContext, IPriceList priceList) : ICarCatalog
{
    public IQueryable<CatalogCar> Cars =>
        from car in dbContext.Cars.AsNoTracking()
        join category in priceList.Categories on car.CategoryId equals category.Id
        select new CatalogCar
        {
            Id = car.Id,
            RegistrationNumber = car.RegistrationNumber,
            MakeId = car.Model.MakeId,
            Make = car.Model.Make.Name,
            ModelId = car.ModelId,
            Model = car.Model.Name,
            CategoryId = car.CategoryId,
            Category = category.Name,
            DailyRate = category.DailyRate,
            Transmission = car.Transmission,
            Drivetrain = car.Drivetrain,
            FuelType = car.FuelType,
            Seats = car.Seats,
            Mileage = car.Mileage,
            Status = car.Status,
            UnavailableReason = car.UnavailableReason,
            PhotoPath = car.PhotoPath,
            Equipment = car.Equipment
                .OrderBy(item => item.Name)
                .Select(item => new CatalogCarEquipment(item.Id, item.Name))
                .ToList(),
        };

    public Task<CatalogCar?> FindAsync(long carId, CancellationToken cancellationToken) =>
        Cars.FirstOrDefaultAsync(car => car.Id == carId, cancellationToken);

    public async Task<IReadOnlyDictionary<long, int>> GetCarCountsByCategoryAsync(
        IReadOnlyCollection<long> categoryIds,
        CancellationToken cancellationToken)
    {
        if (categoryIds.Count == 0)
        {
            return new Dictionary<long, int>();
        }

        return await dbContext.Cars.AsNoTracking()
            .Where(car => categoryIds.Contains(car.CategoryId))
            .GroupBy(car => car.CategoryId)
            .Select(group => new { CategoryId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.CategoryId, row => row.Count, cancellationToken);
    }
}
