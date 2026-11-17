namespace CarRental.Api.Modules.Fleet.Photos;

/// <summary>
/// Recognizes the accepted photo formats (JPEG, PNG, WebP) by the signature at the start of the file. The file name
/// and the <c>Content-Type</c> sent by the client are not trusted, so a renamed script or HTML page is not stored
/// as an image.
/// </summary>
internal static class CarPhotoFormat
{
    /// <summary>Number of leading bytes <see cref="DetectExtension"/> needs.</summary>
    public const int SignatureLength = 12;

    /// <summary>
    /// File extension (with the dot) of the format the <paramref name="header"/> starts, or <see langword="null"/>
    /// when it is none of the accepted formats.
    /// </summary>
    public static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith<byte>([0xFF, 0xD8, 0xFF]))
        {
            return ".jpg";
        }

        if (header.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return ".png";
        }

        // RIFF container: "RIFF", four bytes of size, then the "WEBP" form type.
        if (header.Length >= SignatureLength && header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }
}
