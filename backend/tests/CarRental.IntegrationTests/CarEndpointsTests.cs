using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>/api/staff/cars</c>: the car list, car details, adding and editing cars and changing their status.
/// Every test works on cars with its own registration numbers, so the shared database does not affect it.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CarEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri CarsUri = new($"{ApiEndpoints.StaffPrefix}/cars", UriKind.Relative);

    [Fact]
    public async Task List_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(CarsUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(CarsUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.Admin)]
    public async Task List_ForStaffAndAdmin_Returns200(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.GetAsync(CarsUri);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidCar_Returns201WithTheNormalizedCarAndItsLocation()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var prefix = NewPrefix();

        var response = await staff.PostAsJsonAsync(CarsUri, new CarBody(
            $"  {prefix.ToLowerInvariant()}   1 ",
            dictionaries.YarisId,
            dictionaries.EconomyId,
            Transmission: "Automatic",
            Drivetrain: "Awd",
            FuelType: "Hybrid",
            Seats: 7,
            Mileage: 12_345,
            EquipmentIds: [dictionaries.TempomatId, dictionaries.KlimatyzacjaId, dictionaries.TempomatId]));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var car = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = car.GetProperty("id").GetInt64();
        Assert.Equal($"{CarsUri}/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal($"{prefix} 1", car.GetProperty("registrationNumber").GetString());
        Assert.Equal(dictionaries.ToyotaId, car.GetProperty("makeId").GetInt64());
        Assert.Equal("Toyota", car.GetProperty("make").GetString());
        Assert.Equal("Yaris", car.GetProperty("model").GetString());
        Assert.Equal("Ekonomiczna", car.GetProperty("category").GetString());
        Assert.Equal("Automatic", car.GetProperty("transmission").GetString());
        Assert.Equal("Awd", car.GetProperty("drivetrain").GetString());
        Assert.Equal("Hybrid", car.GetProperty("fuelType").GetString());
        Assert.Equal(7, car.GetProperty("seats").GetInt32());
        Assert.Equal(12_345, car.GetProperty("mileage").GetInt32());
        Assert.Equal("Available", car.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, car.GetProperty("unavailableReason").ValueKind);
        Assert.Equal(JsonValueKind.Null, car.GetProperty("photoUrl").ValueKind);
        Assert.Equal(["Klimatyzacja", "Tempomat"], EquipmentNames(car));

        var details = await staff.GetFromJsonAsync<JsonElement>(response.Headers.Location);
        Assert.Equal(id, details.GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Create_RegistrationTakenInAnotherSpelling_Returns409DuplicateRegistration()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var prefix = NewPrefix();
        await CreateCarAsync(staff, new CarBody($"{prefix} 1", dictionaries.YarisId, dictionaries.EconomyId));

        var response = await staff.PostAsJsonAsync(
            CarsUri,
            new CarBody($"{prefix.ToLowerInvariant()}  1", dictionaries.GolfId, dictionaries.CompactId));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.DuplicateRegistration");
    }

    [Fact]
    public async Task Create_UnknownModelCategoryAndEquipment_Returns400WithCodePerField()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.PostAsJsonAsync(
            CarsUri,
            new CarBody(NewRegistration(), long.MaxValue, long.MaxValue, EquipmentIds: [long.MaxValue]));

        var codes = await ValidationCodesAsync(response);
        Assert.Equal(["Fleet.UnknownModel"], codes["modelId"]);
        Assert.Equal(["Fleet.UnknownCategory"], codes["categoryId"]);
        Assert.Equal(["Fleet.UnknownEquipment"], codes["equipmentIds"]);
    }

    [Fact]
    public async Task Create_InvalidData_Returns400WithCodePerField()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();

        var response = await staff.PostAsJsonAsync(CarsUri, new CarBody(
            string.Empty,
            dictionaries.YarisId,
            dictionaries.EconomyId,
            Transmission: null,
            Drivetrain: null,
            FuelType: null,
            Seats: 0,
            Mileage: -1));

        var codes = await ValidationCodesAsync(response);
        Assert.Equal(["Fleet.RegistrationNumberRequired"], codes["registrationNumber"]);
        Assert.Equal(["Fleet.InvalidTransmission"], codes["transmission"]);
        Assert.Equal(["Fleet.InvalidDrivetrain"], codes["drivetrain"]);
        Assert.Equal(["Fleet.InvalidFuelType"], codes["fuelType"]);
        Assert.Equal(["Fleet.SeatsOutOfRange"], codes["seats"]);
        Assert.Equal(["Fleet.InvalidMileage"], codes["mileage"]);
    }

    [Fact]
    public async Task Get_UnknownId_Returns404CarNotFound()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(CarUri(long.MaxValue));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.CarNotFound");
    }

    [Fact]
    public async Task Update_ReplacesDataAndEquipmentAndKeepsTheStatus()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var id = await CreateCarAsync(staff, new CarBody(
            NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId, EquipmentIds: [dictionaries.KlimatyzacjaId]));
        await ChangeStatusAsync(staff, id, "Unavailable", "Service");
        var registration = NewRegistration();

        var response = await staff.PutAsJsonAsync(CarUri(id), new CarBody(
            registration,
            dictionaries.GolfId,
            dictionaries.CompactId,
            Transmission: "Automatic",
            Drivetrain: "Rwd",
            FuelType: "Diesel",
            Seats: 4,
            Mileage: 50_000,
            EquipmentIds: [dictionaries.TempomatId]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var car = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(registration, car.GetProperty("registrationNumber").GetString());
        Assert.Equal("Volkswagen", car.GetProperty("make").GetString());
        Assert.Equal("Golf", car.GetProperty("model").GetString());
        Assert.Equal("Kompaktowa", car.GetProperty("category").GetString());
        Assert.Equal("Automatic", car.GetProperty("transmission").GetString());
        Assert.Equal("Rwd", car.GetProperty("drivetrain").GetString());
        Assert.Equal("Diesel", car.GetProperty("fuelType").GetString());
        Assert.Equal(4, car.GetProperty("seats").GetInt32());
        Assert.Equal(50_000, car.GetProperty("mileage").GetInt32());
        Assert.Equal(["Tempomat"], EquipmentNames(car));
        Assert.Equal("Unavailable", car.GetProperty("status").GetString());
        Assert.Equal("Service", car.GetProperty("unavailableReason").GetString());
    }

    [Fact]
    public async Task Update_UnknownId_Returns404CarNotFound()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();

        var response = await staff.PutAsJsonAsync(
            CarUri(long.MaxValue),
            new CarBody(NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.CarNotFound");
    }

    [Fact]
    public async Task Update_ToTheRegistrationOfAnotherCar_Returns409DuplicateRegistration()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var taken = NewRegistration();
        await CreateCarAsync(staff, new CarBody(taken, dictionaries.YarisId, dictionaries.EconomyId));
        var id = await CreateCarAsync(staff, new CarBody(NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId));

        var response = await staff.PutAsJsonAsync(CarUri(id), new CarBody(taken, dictionaries.YarisId, dictionaries.EconomyId));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.DuplicateRegistration");
    }

    [Fact]
    public async Task Update_CarWithReservation_KeepsCategoryAndTransmissionButAllowsOtherChanges()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var registration = NewRegistration();
        var id = await CreateCarAsync(staff, new CarBody(registration, dictionaries.YarisId, dictionaries.EconomyId));
        await InsertReservationAsync(id, dictionaries.EconomyId, "Manual");

        var categoryChange = await staff.PutAsJsonAsync(
            CarUri(id),
            new CarBody(registration, dictionaries.YarisId, dictionaries.CompactId));
        var transmissionChange = await staff.PutAsJsonAsync(
            CarUri(id),
            new CarBody(registration, dictionaries.YarisId, dictionaries.EconomyId, Transmission: "Automatic"));
        var mileageChange = await staff.PutAsJsonAsync(
            CarUri(id),
            new CarBody(registration, dictionaries.YarisId, dictionaries.EconomyId, Mileage: 99_000));

        await AssertProblemCodeAsync(categoryChange, HttpStatusCode.Conflict, "Fleet.CarHasReservations");
        await AssertProblemCodeAsync(transmissionChange, HttpStatusCode.Conflict, "Fleet.CarHasReservations");
        Assert.Equal(HttpStatusCode.OK, mileageChange.StatusCode);
        var car = await mileageChange.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(99_000, car.GetProperty("mileage").GetInt32());
        Assert.Equal("Ekonomiczna", car.GetProperty("category").GetString());
    }

    [Fact]
    public async Task ChangeStatus_UnavailableThenAvailable_RecordsHistoryAndClearsTheReason()
    {
        using var client = CreateClient();
        var user = await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);
        var dictionaries = await DictionariesAsync();
        var id = await CreateCarAsync(client, new CarBody(NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId));

        var unavailable = await ChangeStatusAsync(client, id, "Unavailable", "  Broken mirror  ");
        var available = await ChangeStatusAsync(client, id, "Available", "Ignored for this status");

        Assert.Equal("Unavailable", unavailable.GetProperty("status").GetString());
        Assert.Equal("Broken mirror", unavailable.GetProperty("unavailableReason").GetString());
        Assert.Equal("Available", available.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, available.GetProperty("unavailableReason").ValueKind);

        var history = await HistoryAsync(id);
        Assert.Collection(
            history,
            entry =>
            {
                Assert.Equal((CarStatus.Available, CarStatus.Unavailable), (entry.FromStatus, entry.ToStatus));
                Assert.Equal("Broken mirror", entry.Reason);
                Assert.Equal(user.Id, entry.ChangedBy);
            },
            entry =>
            {
                Assert.Equal((CarStatus.Unavailable, CarStatus.Available), (entry.FromStatus, entry.ToStatus));
                Assert.Null(entry.Reason);
                Assert.Equal(user.Id, entry.ChangedBy);
            });
    }

    [Fact]
    public async Task ChangeStatus_Retired_IsStoredWithoutAReason()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var id = await CreateCarAsync(staff, new CarBody(NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId));

        var car = await ChangeStatusAsync(staff, id, "Retired", reason: null);

        Assert.Equal("Retired", car.GetProperty("status").GetString());
        Assert.Equal(CarStatus.Retired, Assert.Single(await HistoryAsync(id)).ToStatus);
    }

    [Fact]
    public async Task ChangeStatus_SameStatusAndReasonAgain_RecordsNothingMore()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var id = await CreateCarAsync(staff, new CarBody(NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId));

        await ChangeStatusAsync(staff, id, "Available", reason: null);
        await ChangeStatusAsync(staff, id, "Unavailable", "Service");
        await ChangeStatusAsync(staff, id, "Unavailable", "Service");
        await ChangeStatusAsync(staff, id, "Unavailable", "Tyres");

        var history = await HistoryAsync(id);
        Assert.Equal(["Service", "Tyres"], history.Select(entry => entry.Reason));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task ChangeStatus_UnavailableWithoutReason_Returns400UnavailableReasonRequired(string? reason)
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var id = await CreateCarAsync(staff, new CarBody(NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId));

        var response = await staff.PutAsJsonAsync(StatusUri(id), new { status = "Unavailable", reason });

        var codes = await ValidationCodesAsync(response);
        Assert.Equal(["Fleet.UnavailableReasonRequired"], codes["reason"]);
        Assert.Empty(await HistoryAsync(id));
    }

    [Fact]
    public async Task ChangeStatus_WithoutStatus_Returns400InvalidStatus()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var id = await CreateCarAsync(staff, new CarBody(NewRegistration(), dictionaries.YarisId, dictionaries.EconomyId));

        var response = await staff.PutAsJsonAsync(StatusUri(id), new { reason = "Service" });

        var codes = await ValidationCodesAsync(response);
        Assert.Equal(["Fleet.InvalidStatus"], codes["status"]);
    }

    [Fact]
    public async Task ChangeStatus_UnknownCar_Returns404CarNotFound()
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.PutAsJsonAsync(StatusUri(long.MaxValue), new { status = "Retired" });

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.CarNotFound");
    }

    [Fact]
    public async Task List_FiltersCombineWithTheSearch()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var prefix = NewPrefix();
        var yaris = await CreateCarAsync(staff, new CarBody(
            $"{prefix} 1", dictionaries.YarisId, dictionaries.EconomyId, Transmission: "Manual", FuelType: "Petrol"));
        var golf = await CreateCarAsync(staff, new CarBody(
            $"{prefix} 2", dictionaries.GolfId, dictionaries.CompactId, Transmission: "Automatic", FuelType: "Diesel"));
        var retiredYaris = await CreateCarAsync(staff, new CarBody(
            $"{prefix} 3", dictionaries.YarisId, dictionaries.CompactId, Transmission: "Manual", FuelType: "Hybrid"));
        await ChangeStatusAsync(staff, retiredYaris, "Retired", reason: null);

        var search = $"search={Uri.EscapeDataString(prefix.ToLowerInvariant())}";

        Assert.Equal([yaris, golf, retiredYaris], await IdsAsync(staff, search));
        Assert.Equal([yaris, retiredYaris], await IdsAsync(staff, $"{search}&makeId={dictionaries.ToyotaId}"));
        Assert.Equal([golf], await IdsAsync(staff, $"{search}&modelId={dictionaries.GolfId}"));
        Assert.Equal([golf, retiredYaris], await IdsAsync(staff, $"{search}&categoryId={dictionaries.CompactId}"));
        Assert.Equal([golf], await IdsAsync(staff, $"{search}&transmission=Automatic"));
        Assert.Equal([retiredYaris], await IdsAsync(staff, $"{search}&fuelType=Hybrid"));
        Assert.Equal([retiredYaris], await IdsAsync(staff, $"{search}&status=Retired"));
        Assert.Equal([yaris], await IdsAsync(staff, $"{search}&status=Available&makeId={dictionaries.ToyotaId}"));
    }

    [Fact]
    public async Task List_SearchMatchesMakeAndModelNames()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var prefix = NewPrefix();
        var golf = await CreateCarAsync(staff, new CarBody($"{prefix} 1", dictionaries.GolfId, dictionaries.CompactId));

        var byModel = await IdsAsync(staff, $"search=golf&pageSize=100&modelId={dictionaries.GolfId}");
        var byMake = await IdsAsync(staff, $"search=VOLKSWAGEN&pageSize=100&modelId={dictionaries.GolfId}");

        Assert.Contains(golf, byModel);
        Assert.Contains(golf, byMake);
    }

    [Fact]
    public async Task List_SortsAndPages()
    {
        using var staff = await SignInStaffAsync();
        var dictionaries = await DictionariesAsync();
        var prefix = NewPrefix();
        var low = await CreateCarAsync(staff, new CarBody($"{prefix} 1", dictionaries.YarisId, dictionaries.EconomyId, Mileage: 100));
        var high = await CreateCarAsync(staff, new CarBody($"{prefix} 2", dictionaries.YarisId, dictionaries.EconomyId, Mileage: 300));
        var middle = await CreateCarAsync(staff, new CarBody($"{prefix} 3", dictionaries.YarisId, dictionaries.EconomyId, Mileage: 200));
        var query = $"search={Uri.EscapeDataString(prefix)}&sort=-mileage&pageSize=2";

        using var firstPage = await GetPageAsync(staff, $"{query}&page=1");
        using var secondPage = await GetPageAsync(staff, $"{query}&page=2");

        Assert.Equal([high, middle], Ids(firstPage));
        Assert.Equal([low], Ids(secondPage));
        Assert.Equal(3, firstPage.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, secondPage.RootElement.GetProperty("page").GetInt32());
    }

    [Theory]
    [InlineData("sort=color", "sort", "Paging.InvalidSort")]
    [InlineData("status=99", "status", "Fleet.InvalidStatus")]
    [InlineData("transmission=99", "transmission", "Fleet.InvalidTransmission")]
    [InlineData("fuelType=99", "fuelType", "Fleet.InvalidFuelType")]
    [InlineData("pageSize=0", "pageSize", "Paging.InvalidPageSize")]
    public async Task List_InvalidQuery_Returns400WithTheCodeForItsField(string query, string field, string code)
    {
        using var staff = await SignInStaffAsync();

        var response = await staff.GetAsync(new Uri($"{CarsUri}?{query}", UriKind.Relative));

        var codes = await ValidationCodesAsync(response);
        Assert.Equal([code], codes[field]);
    }

    private static Uri CarUri(long id) => new($"{CarsUri}/{id}", UriKind.Relative);

    private static Uri StatusUri(long id) => new($"{CarsUri}/{id}/status", UriKind.Relative);

    /// <summary>A unique upper-case prefix of registration numbers, so a search finds only the test's own cars.</summary>
    private static string NewPrefix() => $"T{TestAccounts.NewToken()[..8].ToUpperInvariant()}";

    private static string NewRegistration() => $"{NewPrefix()} 1";

    private static async Task<long> CreateCarAsync(HttpClient client, CarBody body)
    {
        var response = await client.PostAsJsonAsync(CarsUri, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private static async Task<JsonElement> ChangeStatusAsync(HttpClient client, long id, string status, string? reason)
    {
        var response = await client.PutAsJsonAsync(StatusUri(id), new { status, reason });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonDocument> GetPageAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync(new Uri($"{CarsUri}?{query}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static async Task<long[]> IdsAsync(HttpClient client, string query)
    {
        using var page = await GetPageAsync(client, $"{query}&sort=registrationNumber");

        return Ids(page);
    }

    private static long[] Ids(JsonDocument page) =>
        [.. page.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64())];

    private static string[] EquipmentNames(JsonElement car) =>
        [.. car.GetProperty("equipment").EnumerateArray().Select(item => item.GetProperty("name").GetString()!)];

    private static async Task AssertProblemCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(code, problem.GetProperty("code").GetString());
    }

    /// <summary>Error codes per request field of a 400 validation problem.</summary>
    private static async Task<Dictionary<string, string[]>> ValidationCodesAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Validation.Failed", problem.GetProperty("code").GetString());

        return problem.GetProperty("codes").EnumerateObject().ToDictionary(
            field => field.Name,
            field => field.Value.EnumerateArray().Select(code => code.GetString()!).ToArray());
    }

    private async Task<List<CarStatusHistory>> HistoryAsync(long carId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.CarStatusHistory
            .AsNoTracking()
            .Where(entry => entry.CarId == carId)
            .OrderBy(entry => entry.ChangedAt)
            .ThenBy(entry => entry.Id)
            .ToListAsync();
    }

    /// <summary>Ids of seeded makes, models, categories and equipment the tests build their cars from.</summary>
    private async Task<SeededDictionaries> DictionariesAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var models = await dbContext.Models.Where(model => model.Name == "Yaris" || model.Name == "Golf")
            .ToDictionaryAsync(model => model.Name);
        var categories = await dbContext.Categories
            .Where(category => category.Name == "Ekonomiczna" || category.Name == "Kompaktowa")
            .ToDictionaryAsync(category => category.Name, category => category.Id);
        var equipment = await dbContext.Equipment
            .Where(item => item.Name == "Klimatyzacja" || item.Name == "Tempomat")
            .ToDictionaryAsync(item => item.Name, item => item.Id);

        return new SeededDictionaries(
            models["Yaris"].MakeId,
            models["Yaris"].Id,
            models["Golf"].Id,
            categories["Ekonomiczna"],
            categories["Kompaktowa"],
            equipment["Klimatyzacja"],
            equipment["Tempomat"]);
    }

    /// <summary>Inserts a confirmed reservation of the car with committed SQL, so the API sees it.</summary>
    private async Task InsertReservationAsync(long carId, long categoryId, string transmission)
    {
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer);
        var startAt = new DateTimeOffset(2030, 1, 10, 10, 0, 0, TimeSpan.Zero);

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO reservations.reservations (number, customer_id, car_id, category_id, transmission,
                start_at, end_at, daily_rate, penalty_amount, status, created_at)
            VALUES (@number, @customer, @car, @category, @transmission, @start, @end, 129, 0, 'Confirmed', @start)
            """,
            connection);
        command.Parameters.AddWithValue("number", $"R-{TestAccounts.NewToken()}");
        command.Parameters.AddWithValue("customer", customer.Id);
        command.Parameters.AddWithValue("car", carId);
        command.Parameters.AddWithValue("category", categoryId);
        command.Parameters.AddWithValue("transmission", transmission);
        command.Parameters.AddWithValue("start", startAt);
        command.Parameters.AddWithValue("end", startAt.AddDays(3));

        await command.ExecuteNonQueryAsync();
    }

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    /// <summary>
    /// Body of the add and edit requests. Enums are sent as names; <see langword="null"/> sends a missing value.
    /// </summary>
    private sealed record CarBody(
        string RegistrationNumber,
        long ModelId,
        long CategoryId,
        string? Transmission = "Manual",
        string? Drivetrain = "Fwd",
        string? FuelType = "Petrol",
        int Seats = 5,
        int Mileage = 1000,
        long[]? EquipmentIds = null);

    private sealed record SeededDictionaries(
        long ToyotaId,
        long YarisId,
        long GolfId,
        long EconomyId,
        long CompactId,
        long KlimatyzacjaId,
        long TempomatId);
}
