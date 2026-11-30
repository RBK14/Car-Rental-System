using System.Globalization;

using CarRental.Api.Modules.Fleet.Photos;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Gives the seeded cars without a photo the matching file from <c>Seeding/Photos</c> (next to the application),
/// stored like an uploaded photo. A car without a file keeps no photo.
/// </summary>
internal sealed class CarPhotoSeeder(AppDbContext dbContext, CarPhotoStorage storage)
{
    private static readonly string PhotosDirectory = Path.Combine(AppContext.BaseDirectory, "Seeding", "Photos");

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var registrationNumbers = FleetSeedData.Cars.Select(car => car.RegistrationNumber).ToList();
        var cars = await dbContext.Cars
            .Where(car => registrationNumbers.Contains(car.RegistrationNumber) && car.PhotoPath == null)
            .ToListAsync(cancellationToken);

        foreach (var car in cars)
        {
            var file = Path.Combine(PhotosDirectory, FileNameFor(car.RegistrationNumber));
            if (!File.Exists(file))
            {
                continue;
            }

            string photoPath;
            await using (var content = File.OpenRead(file))
            {
                var saved = await storage.SaveAsync(car.Id, content, cancellationToken);
                if (saved.IsError)
                {
                    throw new InvalidOperationException(
                        $"Seed photo {file} was rejected: {saved.FirstError.Code}.");
                }

                photoPath = saved.Value;
            }

            car.SetPhoto(photoPath);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                storage.Delete(photoPath);
                throw;
            }
        }
    }

    /// <summary>File name of a car's photo: lower-case registration number with '-' instead of the space.</summary>
    internal static string FileNameFor(string registrationNumber) =>
        string.Create(CultureInfo.InvariantCulture, $"{registrationNumber.ToLowerInvariant().Replace(' ', '-')}.jpg");
}
