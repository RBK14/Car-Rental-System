using CarRental.Api.Infrastructure.OpenApi;

using Microsoft.Extensions.FileProviders;

namespace CarRental.Api.Modules.Fleet.Photos;

internal static class CarPhotoFiles
{
    /// <summary>
    /// Serves the photo directory under <see cref="CarPhotoStorage.RequestPath"/> without authorization: car photos
    /// are public, the offer shows them to anonymous visitors. A path with no file falls through to the endpoints
    /// and ends as 404.
    /// </summary>
    public static WebApplication UseCarPhotoFiles(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Writing openapi.json at build time starts the host; it must not create directories.
        if (BuildTimeOpenApi.IsGenerating)
        {
            return app;
        }

        var storage = app.Services.GetRequiredService<CarPhotoStorage>();
        Directory.CreateDirectory(storage.RootPath);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(storage.RootPath),
            RequestPath = CarPhotoStorage.RequestPath,

            // Browsers must not guess another type for an uploaded file.
            OnPrepareResponse = context => context.Context.Response.Headers.XContentTypeOptions = "nosniff",
        });

        return app;
    }
}
