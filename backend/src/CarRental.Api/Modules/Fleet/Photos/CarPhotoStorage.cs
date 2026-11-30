using System.Globalization;

using CarRental.Api.SharedKernel;

using ErrorOr;

using Microsoft.Extensions.Options;

namespace CarRental.Api.Modules.Fleet.Photos;

/// <summary>
/// Stores car photos as files under the configured directory (<see cref="CarPhotoOptions.StoragePath"/>), which is
/// served under <see cref="RequestPath"/>. The database keeps only the path relative to that directory.
/// </summary>
internal sealed class CarPhotoStorage(IOptions<CarPhotoOptions> options, IHostEnvironment environment)
{
    /// <summary>URL prefix the photo directory is served under.</summary>
    public const string RequestPath = "/media";

    private const string CarsDirectory = "cars";

    private readonly CarPhotoOptions _options = options.Value;

    /// <summary>Absolute path of the photo directory.</summary>
    public string RootPath { get; } = Path.GetFullPath(options.Value.StoragePath, environment.ContentRootPath);

    /// <summary>URL of a stored photo, or <see langword="null"/> when the car has none.</summary>
    public static string? ToUrl(string? photoPath) => photoPath is null ? null : $"{RequestPath}/{photoPath}";

    /// <summary>
    /// Validates the uploaded file (present, within the size limit, a JPEG, PNG or WebP by its content) and writes it
    /// under a generated name, so nothing from the client ends up in the path.
    /// </summary>
    /// <returns>Path of the stored file relative to the photo directory, with forward slashes.</returns>
    public async Task<ErrorOr<string>> SaveAsync(long carId, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return Errors.Fleet.PhotoRequired;
        }

        await using var content = file.OpenReadStream();

        return await SaveAsync(carId, content, cancellationToken);
    }

    /// <summary>
    /// Same validation and storage as the upload, for a seekable stream (e.g. a file shipped with the application).
    /// </summary>
    /// <returns>Path of the stored file relative to the photo directory, with forward slashes.</returns>
    public async Task<ErrorOr<string>> SaveAsync(long carId, Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Length == 0)
        {
            return Errors.Fleet.PhotoRequired;
        }

        if (content.Length > _options.MaxSizeBytes)
        {
            return Errors.Fleet.PhotoTooLarge;
        }

        var header = new byte[CarPhotoFormat.SignatureLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        if (CarPhotoFormat.DetectExtension(header.AsSpan(0, read)) is not { } extension)
        {
            return Errors.Fleet.UnsupportedPhotoType;
        }

        var fileName = string.Create(CultureInfo.InvariantCulture, $"{carId}-{Guid.NewGuid():N}{extension}");
        var directory = Path.Combine(RootPath, CarsDirectory);
        Directory.CreateDirectory(directory);

        content.Position = 0;
        await using (var target = new FileStream(Path.Combine(directory, fileName), FileMode.CreateNew, FileAccess.Write))
        {
            await content.CopyToAsync(target, cancellationToken);
        }

        return $"{CarsDirectory}/{fileName}";
    }

    /// <summary>
    /// Deletes a stored photo. A missing file is ignored; a path outside the photo directory is never touched.
    /// </summary>
    public void Delete(string? photoPath)
    {
        if (string.IsNullOrEmpty(photoPath))
        {
            return;
        }

        var fullPath = Path.GetFullPath(photoPath, RootPath);
        if (fullPath.StartsWith(RootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal) && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
