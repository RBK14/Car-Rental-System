using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>POST /api/staff/cars/{id}/photo</c> and the stored photos served under <c>/media</c>.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CarPhotoEndpointTests(CarRentalApiFactory factory)
{
    private const int DefaultMaxSizeBytes = 5 * 1024 * 1024;

    private static readonly Uri CarsUri = new($"{ApiEndpoints.StaffPrefix}/cars", UriKind.Relative);

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public async Task Upload_WithoutSession_Returns401()
    {
        using var client = CreateClient();
        using var form = PhotoForm(Png());

        var response = await client.PostAsync(PhotoUri(1), form);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upload_Png_StoresThePhotoAndServesItPublicly()
    {
        using var staff = await SignInStaffAsync();
        var carId = await CreateCarAsync(staff);
        var photo = Png();

        using var form = PhotoForm(photo);
        var response = await staff.PostAsync(PhotoUri(carId), form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var photoUrl = await PhotoUrlAsync(response);
        Assert.StartsWith("/media/cars/", photoUrl, StringComparison.Ordinal);
        Assert.EndsWith(".png", photoUrl, StringComparison.Ordinal);

        using var anonymous = CreateClient();
        var served = await anonymous.GetAsync(new Uri(photoUrl, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", Assert.Single(served.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal(photo, await served.Content.ReadAsByteArrayAsync());

        var details = await staff.GetFromJsonAsync<JsonElement>(new Uri($"{CarsUri}/{carId}", UriKind.Relative));
        Assert.Equal(photoUrl, details.GetProperty("photoUrl").GetString());
    }

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }, ".jpg")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 }, ".webp")]
    public async Task Upload_JpegAndWebp_AreStoredWithTheirExtension(byte[] content, string extension)
    {
        using var staff = await SignInStaffAsync();
        var carId = await CreateCarAsync(staff);

        // The client's file name and content type are ignored; the content decides.
        using var form = PhotoForm(content, fileName: "photo.png", contentType: "image/png");
        var response = await staff.PostAsync(PhotoUri(carId), form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.EndsWith(extension, await PhotoUrlAsync(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Upload_SecondPhoto_ReplacesAndDeletesTheFirst()
    {
        using var staff = await SignInStaffAsync();
        var carId = await CreateCarAsync(staff);

        using var firstForm = PhotoForm(Png());
        var firstUrl = await PhotoUrlAsync(await staff.PostAsync(PhotoUri(carId), firstForm));
        using var secondForm = PhotoForm(Png());
        var secondUrl = await PhotoUrlAsync(await staff.PostAsync(PhotoUri(carId), secondForm));

        Assert.NotEqual(firstUrl, secondUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await staff.GetAsync(new Uri(firstUrl, UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync(new Uri(secondUrl, UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task Upload_NotAnImage_Returns400UnsupportedPhotoType()
    {
        using var staff = await SignInStaffAsync();
        var carId = await CreateCarAsync(staff);

        using var form = PhotoForm(Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>"));
        var response = await staff.PostAsync(PhotoUri(carId), form);

        await AssertFileErrorAsync(response, "Fleet.UnsupportedPhotoType");
    }

    [Fact]
    public async Task Upload_TooLarge_Returns400PhotoTooLarge()
    {
        using var staff = await SignInStaffAsync();
        var carId = await CreateCarAsync(staff);
        var content = new byte[DefaultMaxSizeBytes + 1];
        PngSignature.CopyTo(content, 0);

        using var form = PhotoForm(content);
        var response = await staff.PostAsync(PhotoUri(carId), form);

        await AssertFileErrorAsync(response, "Fleet.PhotoTooLarge");
    }

    [Fact]
    public async Task Upload_WithoutFile_Returns400PhotoRequired()
    {
        using var staff = await SignInStaffAsync();
        var carId = await CreateCarAsync(staff);

        using var form = new MultipartFormDataContent { { new StringContent("x"), "other" } };
        var response = await staff.PostAsync(PhotoUri(carId), form);

        await AssertFileErrorAsync(response, "Fleet.PhotoRequired");
    }

    [Fact]
    public async Task Upload_UnknownCar_Returns404CarNotFound()
    {
        using var staff = await SignInStaffAsync();

        using var form = PhotoForm(Png());
        var response = await staff.PostAsync(PhotoUri(long.MaxValue), form);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Fleet.CarNotFound", problem.GetProperty("code").GetString());
    }

    private static Uri PhotoUri(long carId) => new($"{CarsUri}/{carId}/photo", UriKind.Relative);

    /// <summary>A PNG signature followed by random bytes, so every photo differs.</summary>
    private static byte[] Png() => [.. PngSignature, .. Guid.NewGuid().ToByteArray()];

    private static MultipartFormDataContent PhotoForm(
        byte[] content,
        string fileName = "photo.png",
        string contentType = "image/png")
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    private static async Task<string> PhotoUrlAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var car = await response.Content.ReadFromJsonAsync<JsonElement>();

        return car.GetProperty("photoUrl").GetString()!;
    }

    private static async Task AssertFileErrorAsync(HttpResponseMessage response, string code)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("Validation.Failed", problem.GetProperty("code").GetString());
        Assert.Equal(code, Assert.Single(problem.GetProperty("codes").GetProperty("file").EnumerateArray()).GetString());
    }

    /// <summary>Adds a car through the API, with a model and a category from the seeded data.</summary>
    private async Task<long> CreateCarAsync(HttpClient staff)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var modelId = await dbContext.Models.Select(model => model.Id).FirstAsync();
        var categoryId = await dbContext.Categories.Select(category => category.Id).FirstAsync();

        var response = await staff.PostAsJsonAsync(CarsUri, new
        {
            registrationNumber = $"PH {TestAccounts.NewToken()}",
            modelId,
            categoryId,
            transmission = "Manual",
            drivetrain = "Fwd",
            fuelType = "Petrol",
            seats = 5,
            mileage = 1000,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
