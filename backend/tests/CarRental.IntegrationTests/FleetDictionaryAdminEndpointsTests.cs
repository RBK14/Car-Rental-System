using System.Net;
using System.Net.Http.Json;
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
/// <c>/api/admin/fleet/makes</c>, <c>/api/admin/fleet/models</c> and <c>/api/admin/fleet/equipment</c>: create, rename
/// and delete of fleet dictionaries. Reading stays on the staff fleet routes.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class FleetDictionaryAdminEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri MakesUri = new($"{ApiEndpoints.AdminPrefix}/fleet/makes", UriKind.Relative);
    private static readonly Uri ModelsUri = new($"{ApiEndpoints.AdminPrefix}/fleet/models", UriKind.Relative);
    private static readonly Uri EquipmentUri = new($"{ApiEndpoints.AdminPrefix}/fleet/equipment", UriKind.Relative);
    private static readonly Uri CarsUri = new($"{ApiEndpoints.StaffPrefix}/cars", UriKind.Relative);

    [Theory]
    [InlineData("makes")]
    [InlineData("models")]
    [InlineData("equipment")]
    public async Task Create_WithoutSession_Returns401(string resource)
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync(AdminUri(resource), BodyFor(resource));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer, "makes")]
    [InlineData(Roles.Customer, "models")]
    [InlineData(Roles.Customer, "equipment")]
    [InlineData(Roles.Staff, "makes")]
    [InlineData(Roles.Staff, "models")]
    [InlineData(Roles.Staff, "equipment")]
    public async Task Create_ForNonAdministrator_Returns403(string role, string resource)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.PostAsJsonAsync(AdminUri(resource), BodyFor(resource));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Staff)]
    public async Task Rename_ForNonAdministrator_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.PutAsJsonAsync(MakeUri(long.MaxValue), new { name = NewName() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("makes")]
    [InlineData("models")]
    [InlineData("equipment")]
    public async Task Delete_WithoutSession_Returns401(string resource)
    {
        using var client = CreateClient();

        var response = await client.DeleteAsync(AdminItemUri(resource, long.MaxValue));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer, "makes")]
    [InlineData(Roles.Customer, "models")]
    [InlineData(Roles.Customer, "equipment")]
    [InlineData(Roles.Staff, "makes")]
    [InlineData(Roles.Staff, "models")]
    [InlineData(Roles.Staff, "equipment")]
    public async Task Delete_ForNonAdministrator_Returns403(string role, string resource)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.DeleteAsync(AdminItemUri(resource, long.MaxValue));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateMake_Returns201WithZeroModelCountAndAppearsInStaffDictionary()
    {
        using var admin = await SignInAdminAsync();
        var name = $"  {NewName()}  ";

        var response = await admin.PostAsJsonAsync(MakesUri, new { name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(response.Headers.Location);
        using var created = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetInt64();
        Assert.Equal(name.Trim(), created.RootElement.GetProperty("name").GetString());
        Assert.Equal(0, created.RootElement.GetProperty("modelCount").GetInt32());

        using var staff = await SignInStaffAsync();
        var makes = await staff.GetFromJsonAsync<JsonElement[]>(StaffUri("makes"));
        Assert.Contains(makes!, make => make.GetProperty("id").GetInt64() == id);
    }

    [Fact]
    public async Task CreateMake_WithDuplicateNameDifferingOnlyByCase_Returns409MakeNameTaken()
    {
        using var admin = await SignInAdminAsync();
        var name = NewName();
        (await admin.PostAsJsonAsync(MakesUri, new { name })).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync(MakesUri, new { name = name.ToUpperInvariant() });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.MakeNameTaken");
    }

    [Fact]
    public async Task RenameMake_Returns200WithNewNameAndModelCount()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateMakeAsync(admin, NewName());
        await CreateModelAsync(admin, created.Id, NewName());
        await CreateModelAsync(admin, created.Id, NewName());
        var newName = NewName();

        var response = await admin.PutAsJsonAsync(MakeUri(created.Id), new { name = newName });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(newName, body.RootElement.GetProperty("name").GetString());
        Assert.Equal(created.Id, body.RootElement.GetProperty("id").GetInt64());
        Assert.Equal(2, body.RootElement.GetProperty("modelCount").GetInt32());
    }

    [Fact]
    public async Task RenameMake_ToCurrentNameDifferingOnlyByCase_Returns200()
    {
        using var admin = await SignInAdminAsync();
        var name = NewName().ToLowerInvariant();
        var created = await CreateMakeAsync(admin, name);

        var response = await admin.PutAsJsonAsync(MakeUri(created.Id), new { name = name.ToUpperInvariant() });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(name.ToUpperInvariant(), body.RootElement.GetProperty("name").GetString());
    }

    [Fact]
    public async Task RenameMake_UnknownId_Returns404MakeNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PutAsJsonAsync(MakeUri(long.MaxValue), new { name = NewName() });

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.MakeNotFound");
    }

    [Fact]
    public async Task CreateModel_Returns201WithZeroCarCountAndAppearsInStaffDictionary()
    {
        using var admin = await SignInAdminAsync();
        var make = await CreateMakeAsync(admin, NewName());
        var name = $"  {NewName()}  ";

        var response = await admin.PostAsJsonAsync(ModelsUri, new { makeId = make.Id, name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var created = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetInt64();
        Assert.Equal(make.Id, created.RootElement.GetProperty("makeId").GetInt64());
        Assert.Equal(name.Trim(), created.RootElement.GetProperty("name").GetString());
        Assert.Equal(0, created.RootElement.GetProperty("carCount").GetInt32());

        using var staff = await SignInStaffAsync();
        var models = await staff.GetFromJsonAsync<JsonElement[]>(
            new Uri($"{StaffUri("models")}?makeId={make.Id}", UriKind.Relative));
        Assert.Contains(models!, model => model.GetProperty("id").GetInt64() == id);
    }

    [Fact]
    public async Task CreateModel_WithDuplicateNameWithinMake_Returns409ModelNameTaken()
    {
        using var admin = await SignInAdminAsync();
        var make = await CreateMakeAsync(admin, NewName());
        var name = NewName();
        (await admin.PostAsJsonAsync(ModelsUri, new { makeId = make.Id, name })).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync(
            ModelsUri,
            new { makeId = make.Id, name = name.ToUpperInvariant() });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.ModelNameTaken");
    }

    [Fact]
    public async Task CreateModel_SameNameUnderAnotherMake_Succeeds()
    {
        using var admin = await SignInAdminAsync();
        var first = await CreateMakeAsync(admin, NewName());
        var second = await CreateMakeAsync(admin, NewName());
        var name = NewName();
        (await admin.PostAsJsonAsync(ModelsUri, new { makeId = first.Id, name })).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync(ModelsUri, new { makeId = second.Id, name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CreateModel_UnknownMake_Returns400UnknownMake()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PostAsJsonAsync(ModelsUri, new { makeId = long.MaxValue, name = NewName() });

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Fleet.UnknownMake"], Codes(body, "makeId"));
    }

    [Fact]
    public async Task CreateModel_MissingMakeId_Returns400MakeRequired()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PostAsJsonAsync(ModelsUri, new { name = NewName() });

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Fleet.MakeRequired"], Codes(body, "makeId"));
    }

    [Fact]
    public async Task RenameModel_Returns200WithNewNameAndCarCount()
    {
        using var admin = await SignInAdminAsync();
        var make = await CreateMakeAsync(admin, NewName());
        var created = await CreateModelAsync(admin, make.Id, NewName());
        await CreateCarWithEquipmentAsync(admin, created.Id, []);
        var newName = NewName();

        var response = await admin.PutAsJsonAsync(ModelUri(created.Id), new { name = newName });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(newName, body.RootElement.GetProperty("name").GetString());
        Assert.Equal(make.Id, body.RootElement.GetProperty("makeId").GetInt64());
        Assert.Equal(1, body.RootElement.GetProperty("carCount").GetInt32());
    }

    [Fact]
    public async Task RenameModel_UnknownId_Returns404ModelNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PutAsJsonAsync(ModelUri(long.MaxValue), new { name = NewName() });

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.ModelNotFound");
    }

    [Fact]
    public async Task CreateEquipment_Returns201WithZeroCarCountAndAppearsInStaffDictionary()
    {
        using var admin = await SignInAdminAsync();
        var name = $"  {NewName()}  ";

        var response = await admin.PostAsJsonAsync(EquipmentUri, new { name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var created = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetInt64();
        Assert.Equal(name.Trim(), created.RootElement.GetProperty("name").GetString());
        Assert.Equal(0, created.RootElement.GetProperty("carCount").GetInt32());

        using var staff = await SignInStaffAsync();
        var equipment = await staff.GetFromJsonAsync<JsonElement[]>(StaffUri("equipment"));
        Assert.Contains(equipment!, item => item.GetProperty("id").GetInt64() == id);
    }

    [Fact]
    public async Task CreateEquipment_WithDuplicateNameDifferingOnlyByCase_Returns409EquipmentNameTaken()
    {
        using var admin = await SignInAdminAsync();
        var name = NewName();
        (await admin.PostAsJsonAsync(EquipmentUri, new { name })).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync(EquipmentUri, new { name = name.ToLowerInvariant() });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.EquipmentNameTaken");
    }

    [Fact]
    public async Task RenameEquipment_Returns200WithNewNameAndCarCount()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateEquipmentAsync(admin, NewName());
        var make = await CreateMakeAsync(admin, NewName());
        var model = await CreateModelAsync(admin, make.Id, NewName());
        await CreateCarWithEquipmentAsync(admin, model.Id, [created.Id]);
        var newName = NewName();

        var response = await admin.PutAsJsonAsync(EquipmentItemUri(created.Id), new { name = newName });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(newName, body.RootElement.GetProperty("name").GetString());
        Assert.Equal(1, body.RootElement.GetProperty("carCount").GetInt32());
    }

    [Fact]
    public async Task RenameEquipment_UnknownId_Returns404EquipmentNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PutAsJsonAsync(EquipmentItemUri(long.MaxValue), new { name = NewName() });

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.EquipmentNotFound");
    }

    [Fact]
    public async Task CreateMake_EmptyName_Returns400DictionaryNameRequired()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.PostAsJsonAsync(MakesUri, new { name = "   " });

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Fleet.DictionaryNameRequired"], Codes(body, "name"));
    }

    [Fact]
    public async Task DeleteMake_Unused_Returns204AndGoneFromStaffList()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateMakeAsync(admin, NewName());

        var deleted = await admin.DeleteAsync(MakeUri(created.Id));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using var staff = await SignInStaffAsync();
        var makes = await staff.GetFromJsonAsync<JsonElement[]>(StaffUri("makes"));
        Assert.DoesNotContain(makes!, make => make.GetProperty("id").GetInt64() == created.Id);
    }

    [Fact]
    public async Task DeleteMake_WithModel_Returns409DictionaryItemInUse()
    {
        using var admin = await SignInAdminAsync();
        var make = await CreateMakeAsync(admin, NewName());
        await CreateModelAsync(admin, make.Id, NewName());

        var response = await admin.DeleteAsync(MakeUri(make.Id));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.DictionaryItemInUse");
    }

    [Fact]
    public async Task DeleteMake_UnknownId_Returns404MakeNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.DeleteAsync(MakeUri(long.MaxValue));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.MakeNotFound");
    }

    [Fact]
    public async Task DeleteModel_Unused_Returns204AndGoneFromStaffList()
    {
        using var admin = await SignInAdminAsync();
        var make = await CreateMakeAsync(admin, NewName());
        var model = await CreateModelAsync(admin, make.Id, NewName());

        var deleted = await admin.DeleteAsync(ModelUri(model.Id));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using var staff = await SignInStaffAsync();
        var models = await staff.GetFromJsonAsync<JsonElement[]>(
            new Uri($"{StaffUri("models")}?makeId={make.Id}", UriKind.Relative));
        Assert.DoesNotContain(models!, item => item.GetProperty("id").GetInt64() == model.Id);
    }

    [Fact]
    public async Task DeleteModel_AssignedToCar_Returns409DictionaryItemInUse()
    {
        using var admin = await SignInAdminAsync();
        var make = await CreateMakeAsync(admin, NewName());
        var model = await CreateModelAsync(admin, make.Id, NewName());
        await CreateCarWithEquipmentAsync(admin, model.Id, []);

        var response = await admin.DeleteAsync(ModelUri(model.Id));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.DictionaryItemInUse");
    }

    [Fact]
    public async Task DeleteModel_UnknownId_Returns404ModelNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.DeleteAsync(ModelUri(long.MaxValue));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.ModelNotFound");
    }

    [Fact]
    public async Task DeleteEquipment_Unused_Returns204AndGoneFromStaffList()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateEquipmentAsync(admin, NewName());

        var deleted = await admin.DeleteAsync(EquipmentItemUri(created.Id));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using var staff = await SignInStaffAsync();
        var equipment = await staff.GetFromJsonAsync<JsonElement[]>(StaffUri("equipment"));
        Assert.DoesNotContain(equipment!, item => item.GetProperty("id").GetInt64() == created.Id);
    }

    [Fact]
    public async Task DeleteEquipment_AssignedToCar_Returns409DictionaryItemInUse()
    {
        using var admin = await SignInAdminAsync();
        var equipment = await CreateEquipmentAsync(admin, NewName());
        var make = await CreateMakeAsync(admin, NewName());
        var model = await CreateModelAsync(admin, make.Id, NewName());
        await CreateCarWithEquipmentAsync(admin, model.Id, [equipment.Id]);

        var response = await admin.DeleteAsync(EquipmentItemUri(equipment.Id));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Fleet.DictionaryItemInUse");
    }

    [Fact]
    public async Task DeleteEquipment_UnknownId_Returns404EquipmentNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.DeleteAsync(EquipmentItemUri(long.MaxValue));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Fleet.EquipmentNotFound");
    }

    private static object BodyFor(string resource) =>
        resource == "models"
            ? new { makeId = 1L, name = NewName() }
            : new { name = NewName() };

    private static async Task<CreatedDictionary> CreateMakeAsync(HttpClient admin, string name)
    {
        var response = await admin.PostAsJsonAsync(MakesUri, new { name });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return new CreatedDictionary(body.RootElement.GetProperty("id").GetInt64(), name);
    }

    private static async Task<CreatedDictionary> CreateModelAsync(HttpClient admin, long makeId, string name)
    {
        var response = await admin.PostAsJsonAsync(ModelsUri, new { makeId, name });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return new CreatedDictionary(body.RootElement.GetProperty("id").GetInt64(), name);
    }

    private static async Task<CreatedDictionary> CreateEquipmentAsync(HttpClient admin, string name)
    {
        var response = await admin.PostAsJsonAsync(EquipmentUri, new { name });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return new CreatedDictionary(body.RootElement.GetProperty("id").GetInt64(), name);
    }

    private static Uri AdminUri(string resource) =>
        new($"{ApiEndpoints.AdminPrefix}/fleet/{resource}", UriKind.Relative);

    private static Uri AdminItemUri(string resource, long id) =>
        new($"{AdminUri(resource).OriginalString}/{id}", UriKind.Relative);

    private static Uri StaffUri(string resource) =>
        new($"{ApiEndpoints.StaffPrefix}/fleet/{resource}", UriKind.Relative);

    private static Uri MakeUri(long id) => new($"{MakesUri.OriginalString}/{id}", UriKind.Relative);

    private static Uri ModelUri(long id) => new($"{ModelsUri.OriginalString}/{id}", UriKind.Relative);

    private static Uri EquipmentItemUri(long id) => new($"{EquipmentUri.OriginalString}/{id}", UriKind.Relative);

    private static string NewName() => $"Lk-{Guid.NewGuid():N}";

    private static string NewRegistration() => $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

    private async Task CreateCarWithEquipmentAsync(HttpClient client, long modelId, long[] equipmentIds)
    {
        var categoryId = await EconomyCategoryIdAsync();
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

    private async Task<long> EconomyCategoryIdAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Categories
            .Where(category => category.Name == "Ekonomiczna")
            .Select(category => category.Id)
            .SingleAsync();
    }

    private static async Task AssertProblemCodeAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }

    private static async Task<JsonDocument> AssertValidationFailedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation.Failed", body.RootElement.GetProperty("code").GetString());

        return body;
    }

    private static string[] Codes(JsonDocument body, string field) =>
        [.. body.RootElement.GetProperty("codes").GetProperty(field).EnumerateArray().Select(value => value.GetString()!)];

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

    private sealed record CreatedDictionary(long Id, string Name);
}
