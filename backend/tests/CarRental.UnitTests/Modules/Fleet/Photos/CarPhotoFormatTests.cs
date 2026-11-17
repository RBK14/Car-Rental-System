using System.Text;

using CarRental.Api.Modules.Fleet.Photos;

namespace CarRental.UnitTests.Modules.Fleet.Photos;

public class CarPhotoFormatTests
{
    [Fact]
    public void DetectExtension_Jpeg_ReturnsJpg()
    {
        Assert.Equal(".jpg", CarPhotoFormat.DetectExtension([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10]));
    }

    [Fact]
    public void DetectExtension_Png_ReturnsPng()
    {
        Assert.Equal(".png", CarPhotoFormat.DetectExtension([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00]));
    }

    [Fact]
    public void DetectExtension_Webp_ReturnsWebp()
    {
        Assert.Equal(".webp", CarPhotoFormat.DetectExtension(Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEBPVP8 ")));
    }

    [Theory]
    [InlineData("RIFF\0\0\0\0WAVEfmt ")]
    [InlineData("GIF89a......")]
    [InlineData("<html><body>")]
    [InlineData("%PDF-1.7....")]
    [InlineData("RIFF")]
    [InlineData("")]
    public void DetectExtension_OtherContent_ReturnsNull(string content)
    {
        Assert.Null(CarPhotoFormat.DetectExtension(Encoding.ASCII.GetBytes(content)));
    }

    [Fact]
    public void DetectExtension_TruncatedPngSignature_ReturnsNull()
    {
        Assert.Null(CarPhotoFormat.DetectExtension([0x89, 0x50, 0x4E, 0x47]));
    }
}
