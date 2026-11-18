using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>/api/staff/fleet/makes</c>, <c>/api/staff/fleet/models</c> and <c>/api/staff/fleet/equipment</c>: the lookups
/// of the car form. Other tests add their own rows to the shared database, so the seeded rows are checked as a
/// subset in order.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class FleetLookupEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly HashSet<string> SeededMakes = ["BMW", "Kia", "Skoda", "Tesla", "Toyota", "Volkswagen"];

    [Theory]
    [InlineData("makes")]
    [InlineData("models")]
    [InlineData("equipment")]
    public async Task Lookup_WithoutSession_Returns401(string lookup)
    {
        using var client = CreateClient();

        var response = await client.GetAsync(LookupUri(lookup));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("makes")]
    [InlineData("models")]
    [InlineData("equipment")]
    public async Task Lookup_ForCustomer_Returns403(string lookup)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(LookupUri(lookup));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Makes_ReturnsTheSeededMakesInAlphabeticalOrder()
    {
        using var staff = await SignInStaffAsync();

        var makes = await staff.GetFromJsonAsync<JsonElement[]>(LookupUri("makes"));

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
        var makes = await staff.GetFromJsonAsync<JsonElement[]>(LookupUri("makes"));
        var toyotaId = makes!.Single(make => make.GetProperty("name").GetString() == "Toyota").GetProperty("id").GetInt64();

        var models = await staff.GetFromJsonAsync<JsonElement[]>(new Uri($"{LookupUri("models")}?makeId={toyotaId}", UriKind.Relative));

        Assert.Equal(["Corolla", "RAV4", "Yaris"], Names(models!));
        Assert.All(models!, model => Assert.Equal(toyotaId, model.GetProperty("makeId").GetInt64()));
    }

    [Fact]
    public async Task Models_WithoutAMake_ReturnsModelsOfAllMakes()
    {
        using var staff = await SignInStaffAsync();

        var models = await staff.GetFromJsonAsync<JsonElement[]>(LookupUri("models"));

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
            new Uri($"{LookupUri("models")}?makeId={long.MaxValue}", UriKind.Relative));

        Assert.Empty(models!);
    }

    [Fact]
    public async Task Equipment_ReturnsTheSeededItemsInAlphabeticalOrder()
    {
        using var staff = await SignInStaffAsync();

        var equipment = await staff.GetFromJsonAsync<JsonElement[]>(LookupUri("equipment"));

        var names = Names(equipment!);
        Assert.Equal(
            ["Hak holowniczy", "Kamera cofania", "Klimatyzacja", "Tempomat"],
            names.Where(name => name is "Hak holowniczy" or "Kamera cofania" or "Klimatyzacja" or "Tempomat"));
        Assert.Contains("Apple CarPlay / Android Auto", names);
        Assert.Contains("Podgrzewane fotele", names);
    }

    private static Uri LookupUri(string lookup) =>
        new($"{ApiEndpoints.StaffPrefix}/fleet/{lookup}", UriKind.Relative);

    private static string[] Names(IEnumerable<JsonElement> items) =>
        [.. items.Select(item => item.GetProperty("name").GetString()!)];

    private async Task<HttpClient> SignInStaffAsync()
    {
        var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Staff);

        return client;
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
