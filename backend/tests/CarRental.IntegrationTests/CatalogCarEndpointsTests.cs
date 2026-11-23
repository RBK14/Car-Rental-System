using System.Globalization;
using System.Net;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// Public car offer: <c>GET /api/catalog/cars</c> and <c>GET /api/catalog/cars/{id}</c> (CRS-104).
/// Each test creates its own cars in a new category or make and filters by it, so the seeded cars and the cars of
/// other tests do not affect the results.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CatalogCarEndpointsTests(CarRentalApiFactory factory)
{
    private const string CarsUri = $"{ApiEndpoints.CatalogPrefix}/cars";

    // 24 hours and 1 minute: two started days.
    private static readonly DateTimeOffset From = new(2036, 4, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddHours(24).AddMinutes(1);

    // An anonymous client; it also starts the API (migrations, seeding) before a test inserts rows with plain SQL.
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Search_WithoutSignIn_ReturnsTheCarWithItsPriceForThePeriod()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);

        var page = await SearchAsync($"categoryId={car.CategoryId}");

        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        var item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(car.Id, item.GetProperty("id").GetInt64());
        Assert.Equal(129m, item.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(2, item.GetProperty("days").GetInt32());
        Assert.Equal(258m, item.GetProperty("totalPrice").GetDecimal());
        Assert.Equal("Manual", item.GetProperty("transmission").GetString());
        Assert.Equal(5, item.GetProperty("seats").GetInt32());
    }

    [Fact]
    public async Task Search_DoesNotShowStaffData()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);

        var item = Assert.Single((await SearchAsync($"categoryId={car.CategoryId}")).GetProperty("items").EnumerateArray());

        Assert.False(item.TryGetProperty("registrationNumber", out _));
        Assert.False(item.TryGetProperty("mileage", out _));
        Assert.False(item.TryGetProperty("status", out _));
        Assert.False(item.TryGetProperty("unavailableReason", out _));
    }

    [Fact]
    public async Task Search_ReturnAndPickupAtTheSameTime_DoNotCollide()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), From.AddDays(-2), From, ReservationStatus.Confirmed);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), To, To.AddDays(2), ReservationStatus.Confirmed);

        var page = await SearchAsync($"categoryId={car.CategoryId}");

        Assert.Equal(car.Id, Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Search_ReservationOverlappingByAMinute_HidesTheCar()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(),
            From.AddDays(-2), From.AddMinutes(1), ReservationStatus.Confirmed);

        var page = await SearchAsync($"categoryId={car.CategoryId}");

        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData(nameof(CarStatus.Unavailable))]
    [InlineData(nameof(CarStatus.Retired))]
    public async Task Search_CarOutOfService_IsHidden(string status)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, Enum.Parse<CarStatus>(status));

        var page = await SearchAsync($"categoryId={car.CategoryId}");

        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("transmission=Automatic")]
    [InlineData("drivetrain=Awd")]
    [InlineData("fuelType=Electric")]
    [InlineData("seats=7")]
    [InlineData("seats=6")]
    public async Task Search_Filter_ReturnsOnlyMatchingCars(string filter)
    {
        var plain = await ReservationTestData.InsertAvailableCarAsync(factory);
        var special = await ReservationTestData.InsertAvailableCarAsync(factory, plain.CategoryId);
        await UpdateCarAsync(special.Id, "transmission = 'Automatic', drivetrain = 'Awd', fuel_type = 'Electric', seats = 7");

        var page = await SearchAsync($"categoryId={plain.CategoryId}&{filter}");

        Assert.Equal(special.Id, Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Search_ByMake_ReturnsOnlyCarsOfTheMake()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var makeId = await MakeIdAsync(car.Id);

        var page = await SearchAsync($"makeId={makeId}");

        Assert.Equal(car.Id, Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt64());
    }

    [Theory]
    [InlineData("258", true)]
    [InlineData("258.00", true)]
    [InlineData("257.99", false)]
    [InlineData("129", false)]
    public async Task Search_PriceMax_ComparesTheTotalPriceForThePeriod(string priceMax, bool listed)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);

        var page = await SearchAsync($"categoryId={car.CategoryId}&priceMax={priceMax}");

        Assert.Equal(listed ? 1 : 0, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Search_SortByPrice_OrdersByTheDailyRate()
    {
        var (cheap, expensive) = await InsertTwoCarsOfOneMakeAsync(cheapRate: 100m, expensiveRate: 300m);
        var makeId = await MakeIdAsync(cheap);

        var ascending = await SearchAsync($"makeId={makeId}");
        var descending = await SearchAsync($"makeId={makeId}&sort=-price");

        Assert.Equal([cheap, expensive], Ids(ascending));
        Assert.Equal([expensive, cheap], Ids(descending));
    }

    [Fact]
    public async Task Search_Paging_ReturnsTheRequestedPageAndTheTotalCount()
    {
        var (cheap, expensive) = await InsertTwoCarsOfOneMakeAsync(cheapRate: 100m, expensiveRate: 300m);
        var makeId = await MakeIdAsync(cheap);

        var page = await SearchAsync($"makeId={makeId}&page=2&pageSize=1");

        Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("page").GetInt32());
        Assert.Equal([expensive], Ids(page));
    }

    [Fact]
    public async Task Search_TotalPrice_EqualsThePriceTheDatabaseComputesForAReservation()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var other = await ReservationTestData.InsertAvailableCarAsync(factory, car.CategoryId);
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, other.Id, other.CategoryId, other.Transmission.ToString(), From, To, ReservationStatus.Confirmed,
            dailyRate: car.DailyRate);

        var item = Assert.Single((await SearchAsync($"categoryId={car.CategoryId}")).GetProperty("items").EnumerateArray());

        Assert.Equal(await TotalPriceAsync(reservationId), item.GetProperty("totalPrice").GetDecimal());
    }

    [Theory]
    [InlineData("")]
    [InlineData("from=2036-04-06T10:00:00Z")]
    [InlineData("to=2036-04-06T10:00:00Z")]
    [InlineData("from=2036-04-06T10:00:00Z&to=2036-04-06T10:00:00Z")]
    [InlineData("from=2036-04-06T10:00:00Z&to=2036-04-06T09:59:00Z")]
    public async Task Search_InvalidPeriod_ReturnsInvalidDateRange(string period)
    {
        var response = await _client.GetAsync(new Uri($"{CarsUri}?{period}", UriKind.Relative));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Catalog.InvalidDateRange"], codes["to"]);
    }

    [Fact]
    public async Task Search_InvalidFilters_ReturnsACodeForEachField()
    {
        var response = await _client.GetAsync(new Uri(
            $"{CarsUri}?{Period()}&priceMax=0&seats=0&transmission=99&drivetrain=99&fuelType=99&sort=mileage",
            UriKind.Relative));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Catalog.InvalidPriceMax"], codes["priceMax"]);
        Assert.Equal(["Catalog.InvalidSeats"], codes["seats"]);
        Assert.Equal(["Catalog.InvalidTransmission"], codes["transmission"]);
        Assert.Equal(["Catalog.InvalidDrivetrain"], codes["drivetrain"]);
        Assert.Equal(["Catalog.InvalidFuelType"], codes["fuelType"]);
        Assert.Equal(["Paging.InvalidSort"], codes["sort"]);
    }

    [Fact]
    public async Task Details_FreeCar_IsAvailableWithItsPrice()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);

        var details = await GetDetailsAsync(car.Id);

        Assert.True(details.GetProperty("available").GetBoolean());
        Assert.Equal(car.Id, details.GetProperty("car").GetProperty("id").GetInt64());
        Assert.Equal(258m, details.GetProperty("car").GetProperty("totalPrice").GetDecimal());
    }

    [Fact]
    public async Task Details_ReservedCar_IsReturnedAsNotAvailable()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), From, To, ReservationStatus.PendingPayment);

        var details = await GetDetailsAsync(car.Id);

        Assert.False(details.GetProperty("available").GetBoolean());
    }

    [Fact]
    public async Task Details_TemporarilyUnavailableCar_IsReturnedAsNotAvailable()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, CarStatus.Unavailable);

        var details = await GetDetailsAsync(car.Id);

        Assert.False(details.GetProperty("available").GetBoolean());
    }

    [Fact]
    public async Task Details_RetiredCar_Returns404()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.SetCarStatusAsync(factory, car.Id, CarStatus.Retired);

        var response = await _client.GetAsync(new Uri($"{CarsUri}/{car.Id}?{Period()}", UriKind.Relative));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Catalog.CarNotFound");
    }

    [Fact]
    public async Task Details_UnknownCar_Returns404()
    {
        var response = await _client.GetAsync(new Uri($"{CarsUri}/{long.MaxValue}?{Period()}", UriKind.Relative));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Catalog.CarNotFound");
    }

    [Fact]
    public async Task Details_InvalidPeriod_ReturnsInvalidDateRange()
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);

        var response = await _client.GetAsync(new Uri(
            $"{CarsUri}/{car.Id}?from={Format(To)}&to={Format(From)}",
            UriKind.Relative));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Catalog.InvalidDateRange"], codes["to"]);
    }

    private async Task<JsonElement> SearchAsync(string filters)
    {
        var response = await _client.GetAsync(new Uri($"{CarsUri}?{Period()}&{filters}", UriKind.Relative));
        response.EnsureSuccessStatusCode();

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
    }

    private async Task<JsonElement> GetDetailsAsync(long carId)
    {
        var response = await _client.GetAsync(new Uri($"{CarsUri}/{carId}?{Period()}", UriKind.Relative));
        response.EnsureSuccessStatusCode();

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
    }

    private static long[] Ids(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()).ToArray();

    private static string Period() => $"from={Format(From)}&to={Format(To)}";

    private static string Format(DateTimeOffset value) =>
        Uri.EscapeDataString(value.ToString("O", CultureInfo.InvariantCulture));

    /// <summary>Two cars of the same make, each in its own category with the given daily rate.</summary>
    private async Task<(long Cheap, long Expensive)> InsertTwoCarsOfOneMakeAsync(decimal cheapRate, decimal expensiveRate)
    {
        var cheap = await ReservationTestData.InsertAvailableCarAsync(
            factory, await ReservationTestData.InsertCategoryAsync(factory, cheapRate));
        var expensive = await ReservationTestData.InsertAvailableCarAsync(
            factory, await ReservationTestData.InsertCategoryAsync(factory, expensiveRate));
        await UpdateCarAsync(
            expensive.Id,
            $"model_id = (SELECT model_id FROM fleet.cars WHERE id = {cheap.Id.ToString(CultureInfo.InvariantCulture)})");

        return (cheap.Id, expensive.Id);
    }

    private async Task UpdateCarAsync(long carId, string assignments)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"UPDATE fleet.cars SET {assignments} WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", carId);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> MakeIdAsync(long carId) =>
        await ScalarAsync<long>(
            "SELECT m.make_id FROM fleet.cars c JOIN fleet.models m ON m.id = c.model_id WHERE c.id = @id",
            carId);

    private async Task<decimal> TotalPriceAsync(long reservationId) =>
        await ScalarAsync<decimal>("SELECT total_price FROM reservations.reservations WHERE id = @id", reservationId);

    private async Task<T> ScalarAsync<T>(string sql, long id)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);

        return (T)(await command.ExecuteScalarAsync())!;
    }
}
