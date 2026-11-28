using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Fleet.Photos;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Sets the photo of a car from the <c>file</c> field of a <c>multipart/form-data</c> request (JPEG, PNG or WebP,
/// recognized by content). The file is stored first and the previous photo is deleted only after the car is saved,
/// so a failed request leaves the car with the photo it had.
/// </summary>
internal static class UploadCarPhoto
{
    public static void Map(RouteGroupBuilder group) =>
        // Form endpoints ask for an antiforgery token by default. The API has none: the session cookie is
        // SameSite=Strict, so other sites cannot post this form with the user's session.
        group.MapPost("/{id:long}/photo", HandleAsync)
            .WithName("UploadCarPhoto")
            .DisableAntiforgery()
            .Produces<CarResponse>()
            .ProducesErrors(
                Errors.Fleet.CarNotFound,
                Errors.Fleet.PhotoRequired,
                Errors.Fleet.PhotoTooLarge,
                Errors.Fleet.UnsupportedPhotoType,
                Errors.Fleet.ConcurrentModification);

    private static async Task<IResult> HandleAsync(
        long id,
        IFormFile? file,
        AppDbContext dbContext,
        IPriceList priceList,
        IRentalStatus rentalStatus,
        CarPhotoStorage photoStorage,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Cars.FindAsync([id], cancellationToken) is not { } car)
        {
            return Errors.Fleet.CarNotFound.ToProblem();
        }

        var stored = await photoStorage.SaveAsync(id, file, cancellationToken);
        if (stored.IsError)
        {
            return stored.FirstError.AtField(CarSaveErrors.PhotoFileField).ToProblem();
        }

        var previousPhoto = car.PhotoPath;
        car.SetPhoto(stored.Value);

        var saved = await dbContext.TrySaveChangesAsync(CarSaveErrors.Map, cancellationToken);
        if (saved.IsError)
        {
            photoStorage.Delete(stored.Value);

            return saved.Errors.ToProblem();
        }

        photoStorage.Delete(previousPhoto);

        var updated = await CarQueries.FindAsync(dbContext, priceList, rentalStatus, id, cancellationToken);

        return updated.ToResult(response => TypedResults.Ok(response));
    }
}
