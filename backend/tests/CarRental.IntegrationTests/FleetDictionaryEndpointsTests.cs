using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>/api/staff/fleet/makes</c>, <c>/api/staff/fleet/models</c> and <c>/api/staff/fleet/equipment</c>: the dictionaries
/// of the car form, with usage counters. Other tests add their own rows to the shared database, so the seeded rows are
/// checked as a subset in order.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class FleetDictionaryEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri AdminMakesUri = new($"{ApiEndpoints.AdminPrefix}/fleet/makes", UriKind.Relative);
    private static readonly Uri AdminModelsUri = new($"{ApiEndpoints.AdminPrefix}/fleet/models", UriKind.Relative);
    private static readonly Uri AdminEquipmentUri = new($"{ApiEndpoints.AdminPrefix}/fleet/equipment", UriKind.Relative);
    private static readonly Uri CarsUri = new($"{ApiEndpoints.StaffPrefix}/cars", UriKind.Relative);
    private static readonly HashSet<string> SeededMakes = ["BMW", "Kia", "Skoda", "Tesla", "Toyota", "Volkswagen"];

    [Theory]
    [InlineData("makes")]
    [InlineData("models")]
    [InlineData("equipment")]
    public async Task Dictionary_WithoutSession_Returns401(string dictionary)
    {
        using var client = CreateClient();

        var response = await client.GetAsync(DictionaryUri(dictionary));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("makes")]
    [InlineData("models")]
    [InlineData("equipment")]
    public async Task Dictionary_ForCustomer_Returns403(string dictionary)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(DictionaryUri(dictionary));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Makes_ReturnsTheSeededMakesInAlphabeticalOrder()
    {
        using var staff = await SignInStaffAsync();

        var makes = await staff.GetFromJsonAsync<JsonElement[]>(DictionaryUri("makes"));

        var names = Names(makes!);
        Assert.Equal(
            ["BMW", "Kia", "Skoda", "Tesla", "Toyota", "Volkswagen"],
            names.Where(name => SeededMakes.Contains(name)));
        Assert.All(makes!, make => Assert.True(make.GetProperty("id").GetInt64() > 0));
    }

    [Fact]
    public async Task Models_ForAMake_ReturnsOnlyItsModelsInAlphabeticalOrder()
    {
        using var staff = await SignInStaffAsync();
        var makes = await staff.GetFromJsonAsync<JsonElement[]>(DictionaryUri("makes"));
        var toyotaId = makes!.Single(make => make.GetProperty("name").GetString() == "Toyota").GetProperty("id").GetInt64();

        var models = await staff.GetFromJsonAsync<JsonElement[]>(new Uri($"{DictionaryUri("models")}?makeId={toyotaId}", UriKind.Relative));

        Assert.Equal(["Corolla", "RAV4", "Yaris"], Names(models!));
        Assert.All(models!, model => Assert.Equal(toyotaId, model.GetProperty("makeId").GetInt64()));
    }

    [Fact]
    public async Task Models_WithoutAMake_ReturnsModelsOfAllMakes()
    {
        using var staff = await SignInStaffAsync();

        var models = await staff.GetFromJsonAsync<JsonElement[]>(DictionaryUri("models"));

        var names = Names(models!);
        Assert.Contains("Yaris", names);
        Assert.Contains("Golf", names);
        Assert.Contains("X3", names);
    }

    [Fact]
    public async Task Models_ForAnUnknownMake_ReturnsAnEmptyList()
    {
        using var staff = await SignInStaffAsync();

        var models = await staff.GetFromJsonAsync<JsonElement[]>(
            new Uri($"{DictionaryUri("models")}?makeId={long.MaxValue}", UriKind.Relative));

        Assert.Empty(models!);
    }

    [Fact]
    public async Task Equipment_ReturnsTheSeededItemsInAlphabeticalOrder()
    {
        using var staff = await SignInStaffAsync();

        var equipment = await staff.GetFromJsonAsync<JsonElement[]>(DictionaryUri("equipment"));

        var names = Names(equipment!);
        Assert.Equal(
            ["Hak holowniczy", "Kamera cofania", "Klimatyzacja", "Tempomat"],
            names.Where(name => name is "Hak holowniczy" or "Kamera cofania" or "Klimatyzacja" or "Tempomat"));
        Assert.Contains("Apple CarPlay / Android Auto", names);
        Assert.Contains("Podgrzewane fotele", names);
    }

    [Fact]
    public async Task Makes_IncludesModelCount()
    {
        using var admin = await SignInAdminAsync();
        var makeName = NewName();
        var makeId = await CreateMakeAsync(admin, makeName);
        await CreateModelAsync(admin, makeId, NewName());
        await CreateModelAsync(admin, makeId, NewName());

        using var staff = await SignInStaffAsync();
        var makes = await staff.GetFromJsonAsync<JsonElement[]>(DictionaryUri("makes"));
        var make = makes!.Single(item => item.GetProperty("id").GetInt64() == makeId);

        Assert.Equal(2, make.GetProperty("modelCount").GetInt32());
    }

    [Fact]
    public async Task ModelsAndEquipment_IncludeCarCount()
    {
        using var admin = await SignInAdminAsync();
        var makeId = await CreateMakeAsync(admin, NewName());
        var modelId = await CreateModelAsync(admin, makeId, NewName());
        var equipmentId = await CreateEquipmentAsync(admin, NewName());
        await CreateCarAsync(admin, modelId, [equipmentId]);

        using var staff = await SignInStaffAsync();
        var models = await staff.GetFromJsonAsync<JsonElement[]>(
            new Uri($"{DictionaryUri("models")}?makeId={makeId}", UriKind.Relative));
        var equipment = await staff.GetFromJsonAsync<JsonElement[]>(DictionaryUri("equipment"));
        var model = models!.Single(item => item.GetProperty("id").GetInt64() == modelId);
        var item = equipment!.Single(entry => entry.GetProperty("id").GetInt64() == equipmentId);

        Assert.Equal(1, model.GetProperty("carCount").GetInt32());
        Assert.Equal(1, item.GetProperty("carCount").GetInt32());
    }

    private static Uri DictionaryUri(string dictionary) =>
        new($"{ApiEndpoints.StaffPrefix}/fleet/{dictionary}", UriKind.Relative);

    private static string[] Names(IEnumerable<JsonElement> items) =>
        [.. items.Select(item => item.GetProperty("name").GetString()!)];

    private static string NewName() => $"Lk-{Guid.NewGuid():N}";

    private static string NewRegistration() => $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

    private static async Task<long> CreateMakeAsync(HttpClient admin, string name)
    {
        var response = await admin.PostAsJsonAsync(AdminMakesUri, new { name });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private static async Task<long> CreateModelAsync(HttpClient admin, long makeId, string name)
    {
        var response = await admin.PostAsJsonAsync(AdminModelsUri, new { makeId, name });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private static async Task<long> CreateEquipmentAsync(HttpClient admin, string name)
    {
        var response = await admin.PostAsJsonAsync(AdminEquipmentUri, new { name });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private static async Task CreateCarAsync(HttpClient client, long modelId, long[] equipmentIds)
    {
        var categories = await client.GetFromJsonAsync<JsonElement[]>(
            new Uri($"{ApiEndpoints.StaffPrefix}/categories", UriKind.Relative));
        var categoryId = categories!
            .Single(category => category.GetProperty("name").GetString() == "Ekonomiczna")
            .GetProperty("id")
            .GetInt64();

        var response = await client.PostAsJsonAsync(CarsUri, new
        {
            registrationNumber = NewRegistration(),
            modelId,
            categoryId,
            transmission = "Manual",
            drivetrain = "Fwd",
            fuelType = "Petrol",
            seats = 5,
            mileage = 1000,
            equipmentIds,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task<HttpClient> SignInAdminAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Admin);

        return client;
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
