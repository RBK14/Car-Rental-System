namespace CarRental.Api.Modules.Fleet.Photos;

/// <summary>
/// Settings of car photo storage (configuration section <c>CarPhotos</c>).
/// </summary>
internal sealed class CarPhotoOptions
{
    public const string SectionName = "CarPhotos";

    /// <summary>
    /// Directory the photos are written to and served from under <c>/media</c>; in production a mounted volume.
    /// A relative path is resolved against the content root of the API.
    /// </summary>
    public string StoragePath { get; init; } = "media";

    /// <summary>
    /// Largest accepted photo file, in bytes.
    /// </summary>
    public long MaxSizeBytes { get; init; } = 5 * 1024 * 1024;
}
