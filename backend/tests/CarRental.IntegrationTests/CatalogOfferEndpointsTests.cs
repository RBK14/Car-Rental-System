using System.Globalization;
using System.Net;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// The public offer around the car search: <c>GET /api/catalog/filters</c>, <c>GET /api/catalog/featured</c>,
/// <c>GET /api/catalog/fleet</c> and <c>GET /api/catalog/price</c> (CRS-108). The database is shared with the seeded data and other tests, so the
/// filter tests look for their own rows instead of comparing whole lists.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CatalogOfferEndpointsTests(CarRentalApiFactory factory)
{
    private const string FiltersUri = $"{ApiEndpoints.CatalogPrefix}/filters";
    private const string FeaturedUri = $"{ApiEndpoints.CatalogPrefix}/featured";
    private const string FleetUri = $"{ApiEndpoints.CatalogPrefix}/fleet";
    private const string PriceUri = $"{ApiEndpoints.CatalogPrefix}/price";

    // Low enough for the first page of the fleet list, but above the 0.01 of the featured tests: at an equal rate the
    // older category is featured first, so their result would depend on the order of the tests.
    private const decimal FleetTestDailyRate = 0.02m;

    // 24 hours and 1 minute: two started days.
    private static readonly DateTimeOffset From = new(2036, 4, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddHours(24).AddMinutes(1);

    // An anonymous client; it also starts the API (migrations, seeding) before a test inserts rows with plain SQL.
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Filters_WithoutSignIn_ListTheCategoryAndMakeOfAnOfferedCar()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(
            factory, await ReservationTestData.InsertCategoryAsync(factory, 137.50m));
        var makeId = await MakeIdAsync(car.Id);

        var filters = await GetFiltersAsync();

        var category = Assert.Single(
            filters.GetProperty("categories").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == car.CategoryId);
        Assert.Equal(137.50m, category.GetProperty("dailyRate").GetDecimal());
        Assert.StartsWith("Category ", category.GetProperty("name").GetString(), StringComparison.Ordinal);
        Assert.Contains(MakeIds(filters), id => id == makeId);
    }

    [Fact]
    public async Task Filters_CategoryWithoutCarsOrWithRetiredCarsOnly_IsNotListed()
    {
        var emptyCategoryId = await ReservationTestData.InsertCategoryAsync(factory, 150m);
        var retired = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, retired.Id, CarStatus.Retired);
        var retiredMakeId = await MakeIdAsync(retired.Id);

        var filters = await GetFiltersAsync();

        Assert.DoesNotContain(CategoryIds(filters), id => id == emptyCategoryId || id == retired.CategoryId);
        Assert.DoesNotContain(MakeIds(filters), id => id == retiredMakeId);
    }

    [Fact]
    public async Task Filters_TemporarilyUnavailableCar_StaysInTheOffer()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, CarStatus.Unavailable);

        var filters = await GetFiltersAsync();

        Assert.Contains(CategoryIds(filters), id => id == car.CategoryId);
    }

    [Fact]
    public async Task Filters_ListEveryTransmissionDrivetrainAndFuelType()
    {
        var filters = await GetFiltersAsync();

        Assert.Equal(["Manual", "Automatic"], Strings(filters, "transmissions"));
        Assert.Equal(["Fwd", "Rwd", "Awd"], Strings(filters, "drivetrains"));
        Assert.Equal(["Petrol", "Diesel", "Hybrid", "Electric"], Strings(filters, "fuelTypes"));
    }

    [Fact]
    public async Task Filters_PriceRange_SpansTheDailyRatesOfTheListedCategories()
    {
        await ReservationTestData.InsertAvailableCarAsync(factory, await ReservationTestData.InsertCategoryAsync(factory, 9_999m));

        var filters = await GetFiltersAsync();

        var rates = filters.GetProperty("categories").EnumerateArray()
            .Select(item => item.GetProperty("dailyRate").GetDecimal())
            .ToList();
        Assert.Equal(rates.Min(), filters.GetProperty("minDailyRate").GetDecimal());
        Assert.Equal(rates.Max(), filters.GetProperty("maxDailyRate").GetDecimal());
        Assert.Equal(9_999m, filters.GetProperty("maxDailyRate").GetDecimal());
    }

    [Fact]
    public async Task Featured_WithoutSignIn_PicksAnAvailableCarWithAPhotoFromTheCheapestCategory()
    {
        // The lowest possible rate puts the category first, ahead of the seeded ones.
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 0.01m);
        var unavailableWithPhoto = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await SetPhotoAsync(unavailableWithPhoto.Id);
        await ReservationTestData.SetCarStatusAsync(factory, unavailableWithPhoto.Id, CarStatus.Unavailable);
        var withoutPhoto = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var withPhoto = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await SetPhotoAsync(withPhoto.Id);

        var featured = await GetFeaturedAsync();

        var first = featured[0];
        Assert.Equal(withPhoto.Id, first.GetProperty("id").GetInt64());
        Assert.Equal(0.01m, first.GetProperty("dailyRate").GetDecimal());
        Assert.NotNull(first.GetProperty("photoUrl").GetString());
        Assert.DoesNotContain(featured, car => car.GetProperty("id").GetInt64() == withoutPhoto.Id);
    }

    [Fact]
    public async Task Featured_ReturnsAtMostThreeCarsFromDifferentCategoriesWithoutPeriodPriceOrStaffData()
    {
        var featured = await GetFeaturedAsync();

        Assert.InRange(featured.Count, 1, 3);
        Assert.Equal(
            featured.Count,
            featured.Select(car => car.GetProperty("categoryId").GetInt64()).Distinct().Count());
        Assert.All(featured, car =>
        {
            Assert.False(car.TryGetProperty("days", out _));
            Assert.False(car.TryGetProperty("totalPrice", out _));
            Assert.False(car.TryGetProperty("registrationNumber", out _));
            Assert.False(car.TryGetProperty("mileage", out _));
            Assert.False(car.TryGetProperty("status", out _));
        });
    }

    [Fact]
    public async Task Featured_RetiredOrUnavailableCars_AreNotFeatured()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 0.01m);
        var retired = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await ReservationTestData.SetCarStatusAsync(factory, retired.Id, CarStatus.Retired);
        var unavailable = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await ReservationTestData.SetCarStatusAsync(factory, unavailable.Id, CarStatus.Unavailable);

        var featured = await GetFeaturedAsync();

        Assert.DoesNotContain(featured, car => car.GetProperty("categoryId").GetInt64() == categoryId);
    }

    [Fact]
    public async Task Fleet_WithoutSignIn_ListsAvailableAndUnavailableCarsButNotRetiredOnes()
    {
        // A very low rate puts the category on the first page of the default price sort.
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, FleetTestDailyRate);
        var available = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        var unavailable = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await ReservationTestData.SetCarStatusAsync(factory, unavailable.Id, CarStatus.Unavailable);
        var retired = await ReservationTestData.InsertAvailableCarAsync(factory, categoryId);
        await ReservationTestData.SetCarStatusAsync(factory, retired.Id, CarStatus.Retired);

        var fleet = await GetFleetAsync("pageSize=100");

        var ids = fleet.GetProperty("items").EnumerateArray().Select(car => car.GetProperty("id").GetInt64()).ToList();
        Assert.Contains(available.Id, ids);
        Assert.Contains(unavailable.Id, ids);
        Assert.DoesNotContain(retired.Id, ids);
        Assert.Equal(1, fleet.GetProperty("page").GetInt32());
        Assert.Equal(100, fleet.GetProperty("pageSize").GetInt32());
        Assert.True(fleet.GetProperty("totalCount").GetInt32() >= 2);
    }

    [Fact]
    public async Task Fleet_ReturnsTheDailyRateWithoutPeriodPriceOrStaffData()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(
            factory, await ReservationTestData.InsertCategoryAsync(factory, FleetTestDailyRate));

        var fleet = await GetFleetAsync("pageSize=100");

        var item = Assert.Single(
            fleet.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == car.Id);
        Assert.Equal(FleetTestDailyRate, item.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(car.CategoryId, item.GetProperty("categoryId").GetInt64());
        Assert.False(item.TryGetProperty("days", out _));
        Assert.False(item.TryGetProperty("totalPrice", out _));
        Assert.False(item.TryGetProperty("registrationNumber", out _));
        Assert.False(item.TryGetProperty("mileage", out _));
        Assert.False(item.TryGetProperty("status", out _));
    }

    [Fact]
    public async Task Fleet_ByDefault_IsSortedByTheDailyRate()
    {
        var fleet = await GetFleetAsync("pageSize=100");

        var rates = fleet.GetProperty("items").EnumerateArray()
            .Select(car => car.GetProperty("dailyRate").GetDecimal())
            .ToList();
        Assert.Equal(rates.Order(), rates);
    }

    [Fact]
    public async Task Fleet_UnknownSort_ReturnsInvalidSort()
    {
        var response = await _client.GetAsync(new Uri($"{FleetUri}?sort=registrationNumber", UriKind.Relative));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Paging.InvalidSort"], codes["sort"]);
    }

    [Fact]
    public async Task Price_WithoutSignIn_ReturnsTheStartedDaysTheRateAndTheTotal()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 129m);

        var price = await GetPriceAsync(categoryId, From, To);

        Assert.Equal(2, price.GetProperty("days").GetInt32());
        Assert.Equal(129m, price.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(258m, price.GetProperty("totalPrice").GetDecimal());
    }

    [Fact]
    public async Task Price_ExactlyOneDayAndAShortRental_AreChargedAsOneDay()
    {
        var categoryId = await ReservationTestData.InsertCategoryAsync(factory, 99.99m);

        var day = await GetPriceAsync(categoryId, From, From.AddHours(24));
        var hour = await GetPriceAsync(categoryId, From, From.AddHours(1));

        Assert.Equal(1, day.GetProperty("days").GetInt32());
        Assert.Equal(99.99m, day.GetProperty("totalPrice").GetDecimal());
        Assert.Equal(1, hour.GetProperty("days").GetInt32());
    }

    [Fact]
    public async Task Price_UnknownCategory_Returns404()
    {
        var response = await _client.GetAsync(PriceRequest($"categoryId={long.MaxValue}&{Period(From, To)}"));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Catalog.CategoryNotFound");
    }

    [Theory]
    [InlineData("")]
    [InlineData("from=2036-04-06T10:00:00Z")]
    [InlineData("to=2036-04-06T10:00:00Z")]
    [InlineData("from=2036-04-06T10:00:00Z&to=2036-04-06T10:00:00Z")]
    [InlineData("from=2036-04-06T10:00:00Z&to=2036-04-06T09:59:00Z")]
    public async Task Price_InvalidPeriod_ReturnsInvalidDateRange(string period)
    {
        var response = await _client.GetAsync(PriceRequest($"categoryId=1&{period}"));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Catalog.InvalidDateRange"], codes["to"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("categoryId=0&")]
    [InlineData("categoryId=-5&")]
    public async Task Price_MissingOrInvalidCategoryId_ReturnsCategoryIdRequired(string categoryId)
    {
        var response = await _client.GetAsync(PriceRequest($"{categoryId}{Period(From, To)}"));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Catalog.CategoryIdRequired"], codes["categoryId"]);
    }

    private async Task<JsonElement> GetFiltersAsync()
    {
        var response = await _client.GetAsync(new Uri(FiltersUri, UriKind.Relative));
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<List<JsonElement>> GetFeaturedAsync()
    {
        var response = await _client.GetAsync(new Uri(FeaturedUri, UriKind.Relative));
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync()).EnumerateArray().ToList();
    }

    private async Task<JsonElement> GetFleetAsync(string query)
    {
        var response = await _client.GetAsync(new Uri($"{FleetUri}?{query}", UriKind.Relative));
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<JsonElement> GetPriceAsync(long categoryId, DateTimeOffset from, DateTimeOffset to)
    {
        var categoryParameter = categoryId.ToString(CultureInfo.InvariantCulture);
        var response = await _client.GetAsync(PriceRequest($"categoryId={categoryParameter}&{Period(from, to)}"));
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private static Uri PriceRequest(string query) => new($"{PriceUri}?{query}", UriKind.Relative);

    private static long[] CategoryIds(JsonElement filters) =>
        filters.GetProperty("categories").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()).ToArray();

    private static long[] MakeIds(JsonElement filters) =>
        filters.GetProperty("makes").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()).ToArray();

    private static string[] Strings(JsonElement filters, string property) =>
        filters.GetProperty(property).EnumerateArray().Select(item => item.GetString()!).ToArray();

    private static string Period(DateTimeOffset from, DateTimeOffset to) => $"from={Format(from)}&to={Format(to)}";

    private static string Format(DateTimeOffset value) =>
        Uri.EscapeDataString(value.ToString("O", CultureInfo.InvariantCulture));

    private async Task SetPhotoAsync(long carId)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "UPDATE fleet.cars SET photo_path = @path WHERE id = @id",
            connection);
        command.Parameters.AddWithValue("path", $"cars/{carId.ToString(CultureInfo.InvariantCulture)}.jpg");
        command.Parameters.AddWithValue("id", carId);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> MakeIdAsync(long carId)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT m.make_id FROM fleet.cars c JOIN fleet.models m ON m.id = c.model_id WHERE c.id = @id",
            connection);
        command.Parameters.AddWithValue("id", carId);

        return (long)(await command.ExecuteScalarAsync())!;
    }
}
