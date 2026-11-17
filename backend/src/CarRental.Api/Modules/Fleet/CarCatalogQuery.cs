using CarRental.Api.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Fleet;

/// <summary>
/// <see cref="ICarCatalogQuery"/> backed by the fleet tables, joined with the categories of the Catalog module by id.
/// </summary>
internal sealed class CarCatalogQuery(AppDbContext dbContext) : ICarCatalogQuery
{
    public IQueryable<CatalogCar> Cars =>
        from car in dbContext.Cars.AsNoTracking()
        join category in dbContext.Categories on car.CategoryId equals category.Id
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
            PhotoPath = car.PhotoPath,
            Equipment = car.Equipment
                .OrderBy(item => item.Name)
                .Select(item => new CatalogCarEquipment(item.Id, item.Name))
                .ToList(),
        };

    public Task<CatalogCar?> FindAsync(long carId, CancellationToken cancellationToken) =>
        Cars.FirstOrDefaultAsync(car => car.Id == carId, cancellationToken);
}
