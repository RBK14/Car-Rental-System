using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CarRental.IntegrationTests;

/// <summary>
/// <c>/api/admin/categories</c>: browsing, creating, renaming, changing the daily rate and deleting unused categories.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CategoryEndpointsTests(CarRentalApiFactory factory)
{
    private static readonly Uri CategoriesUri = new($"{ApiEndpoints.AdminPrefix}/categories", UriKind.Relative);

    private static readonly Uri StaffCategoriesUri = new($"{ApiEndpoints.StaffPrefix}/categories", UriKind.Relative);

    [Fact]
    public async Task List_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(CategoriesUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Staff)]
    public async Task List_ForNonAdministrator_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.GetAsync(CategoriesUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Staff)]
    public async Task Create_ForNonAdministrator_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.PostAsJsonAsync(CategoriesUri, new { name = NewName(), dailyRate = 100m });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_Returns201AndLocationLeadsToGet()
    {
        using var admin = await SignInAdminAsync();
        var name = $"  {NewName()}  ";

        var response = await admin.PostAsJsonAsync(CategoriesUri, new { name, dailyRate = 175.50m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var created = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetInt64();
        Assert.Equal($"{CategoriesUri.OriginalString}/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal(name.Trim(), created.RootElement.GetProperty("name").GetString());
        Assert.Equal(175.50m, created.RootElement.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(0, created.RootElement.GetProperty("carCount").GetInt32());

        var fetched = await admin.GetAsync(response.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        using var category = JsonDocument.Parse(await fetched.Content.ReadAsStringAsync());
        Assert.Equal(id, category.RootElement.GetProperty("id").GetInt64());
        Assert.Equal(name.Trim(), category.RootElement.GetProperty("name").GetString());
        Assert.Equal(175.50m, category.RootElement.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(0, category.RootElement.GetProperty("carCount").GetInt32());
    }

    [Fact]
    public async Task Get_CategoryWithCars_ReturnsCarCountIncludingRetired()
    {
        using var admin = await SignInAdminAsync();
        var category = await CreateCategoryAsync(admin, NewName(), 100m);
        await SeedCarAndCustomerAsync(category.Id);
        await SeedCarAndCustomerAsync(category.Id, CarStatus.Retired);

        var response = await admin.GetAsync(CategoryUri(category.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, body.RootElement.GetProperty("carCount").GetInt32());
    }

    [Fact]
    public async Task List_IncludesCarCount()
    {
        using var admin = await SignInAdminAsync();
        // Rates near Category.MaxDailyRate so they stay on page 1 despite other seeded categories.
        var unused = await CreateCategoryAsync(admin, NewName(), 9_950m);
        var used = await CreateCategoryAsync(admin, NewName(), 9_940m);
        await SeedCarAndCustomerAsync(used.Id);

        using var page = await GetAsync(admin, $"{CategoriesUri}?sort=-dailyRate&pageSize=100");
        var unusedItem = page.RootElement.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("id").GetInt64() == unused.Id);
        var usedItem = page.RootElement.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("id").GetInt64() == used.Id);

        Assert.Equal(0, unusedItem.GetProperty("carCount").GetInt32());
        Assert.Equal(1, usedItem.GetProperty("carCount").GetInt32());
    }

    [Fact]
    public async Task StaffCategories_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(StaffCategoriesUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task StaffCategories_ForCustomer_Returns403()
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        var response = await client.GetAsync(StaffCategoriesUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task StaffCategories_ReturnsNamesInAlphabeticalOrder()
    {
        using var admin = await SignInAdminAsync();
        var token = Guid.NewGuid().ToString("N")[..8];
        var names = new[] { $"Z-Cat-{token}", $"A-Cat-{token}", $"M-Cat-{token}" };
        foreach (var name in names)
        {
            (await admin.PostAsJsonAsync(CategoriesUri, new { name, dailyRate = 100m })).EnsureSuccessStatusCode();
        }

        using var staff = CreateClient();
        await TestUsers.SignInAsync(staff, factory.Services, Roles.Staff);
        var categories = await staff.GetFromJsonAsync<JsonElement[]>(StaffCategoriesUri);

        var matching = categories!
            .Where(item => item.GetProperty("name").GetString()!.EndsWith(token, StringComparison.Ordinal))
            .Select(item => item.GetProperty("name").GetString()!)
            .ToList();

        Assert.Equal([$"A-Cat-{token}", $"M-Cat-{token}", $"Z-Cat-{token}"], matching);
        Assert.All(
            categories!.Where(item => item.GetProperty("name").GetString()!.EndsWith(token, StringComparison.Ordinal)),
            item =>
            {
                Assert.True(item.TryGetProperty("id", out _));
                Assert.True(item.TryGetProperty("name", out _));
                Assert.False(item.TryGetProperty("dailyRate", out _));
                Assert.False(item.TryGetProperty("carCount", out _));
            });
    }

    [Fact]
    public async Task Create_WithDuplicateNameDifferingOnlyByCase_Returns409CategoryNameTaken()
    {
        using var admin = await SignInAdminAsync();
        var name = NewName();
        (await admin.PostAsJsonAsync(CategoriesUri, new { name, dailyRate = 100m })).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync(CategoriesUri, new { name = name.ToUpperInvariant(), dailyRate = 120m });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Catalog.CategoryNameTaken");
    }

    [Fact]
    public async Task Rename_WithDuplicateNameDifferingOnlyByCase_Returns409CategoryNameTaken()
    {
        using var admin = await SignInAdminAsync();
        var first = NewName();
        var second = NewName();
        (await admin.PostAsJsonAsync(CategoriesUri, new { name = first, dailyRate = 100m })).EnsureSuccessStatusCode();
        var created = await admin.PostAsJsonAsync(CategoriesUri, new { name = second, dailyRate = 110m });
        created.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("id").GetInt64();

        var response = await admin.PutAsJsonAsync(CategoryUri(id), new { name = first.ToLowerInvariant() });

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Catalog.CategoryNameTaken");
    }

    [Fact]
    public async Task List_PagedAndSortedByDailyRateDescending_OrdersCategories()
    {
        using var admin = await SignInAdminAsync();
        var token = Guid.NewGuid().ToString("N")[..8];
        // Rates near Category.MaxDailyRate so they stay on page 1 despite other seeded categories.
        var rates = new[] { 9_970m, 9_990m, 9_980m };
        foreach (var rate in rates)
        {
            (await admin.PostAsJsonAsync(
                CategoriesUri,
                new { name = $"Sort{token}-{rate}", dailyRate = rate })).EnsureSuccessStatusCode();
        }

        using var page = await GetAsync(admin, $"{CategoriesUri}?sort=-dailyRate&pageSize=100");
        var matching = page.RootElement.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("name").GetString()!.StartsWith($"Sort{token}-", StringComparison.Ordinal))
            .Select(item => item.GetProperty("dailyRate").GetDecimal())
            .ToList();

        Assert.Equal([9_990m, 9_980m, 9_970m], matching);

        using var paged = await GetAsync(
            admin,
            $"{CategoriesUri}?sort=-dailyRate&pageSize=2&page=1");
        Assert.Equal(2, paged.RootElement.GetProperty("items").GetArrayLength());
        Assert.True(paged.RootElement.GetProperty("totalCount").GetInt32() >= 3);
        Assert.Equal(
            [9_990m, 9_980m],
            paged.RootElement.GetProperty("items").EnumerateArray()
                .Select(item => item.GetProperty("dailyRate").GetDecimal())
                .ToArray());
    }

    [Fact]
    public async Task Rename_Returns200WithNewName()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateCategoryAsync(admin, NewName(), 100m);
        var newName = NewName();

        var response = await admin.PutAsJsonAsync(CategoryUri(created.Id), new { name = newName });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(newName, body.RootElement.GetProperty("name").GetString());
        Assert.Equal(100m, body.RootElement.GetProperty("dailyRate").GetDecimal());
    }

    [Fact]
    public async Task ChangeRate_Returns200WithNewRate()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateCategoryAsync(admin, NewName(), 100m);

        var response = await admin.PutAsJsonAsync(RateUri(created.Id), new { dailyRate = 250.75m });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(250.75m, body.RootElement.GetProperty("dailyRate").GetDecimal());
        Assert.Equal(created.Name, body.RootElement.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Get_UnknownId_Returns404CategoryNotFound()
    {
        using var admin = await SignInAdminAsync();

        var response = await admin.GetAsync(CategoryUri(long.MaxValue));

        await AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Catalog.CategoryNotFound");
    }

    [Fact]
    public async Task ChangeRate_WithInvalidRate_Returns400WithDailyRateCode()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateCategoryAsync(admin, NewName(), 100m);

        var response = await admin.PutAsJsonAsync(RateUri(created.Id), new { dailyRate = 0m });

        using var body = await AssertValidationFailedAsync(response);
        Assert.Equal(["Catalog.InvalidDailyRate"], Codes(body, "dailyRate"));
    }

    [Fact]
    public async Task ChangeRate_DoesNotChangeExistingReservationPrice_Rb07()
    {
        using var admin = await SignInAdminAsync();
        var category = await CreateCategoryAsync(admin, NewName(), 150m);
        var (carId, customerId) = await SeedCarAndCustomerAsync(category.Id);
        var startAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var reservationId = await InsertReservationAsync(
            customerId, carId, category.Id, startAt, startAt.AddHours(25), dailyRate: 150m);

        var response = await admin.PutAsJsonAsync(RateUri(category.Id), new { dailyRate = 300m });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reservation = await dbContext.Reservations.AsNoTracking()
            .SingleAsync(existing => existing.Id == reservationId);

        Assert.Equal(150m, reservation.DailyRate);
        Assert.Equal(2, reservation.Days);
        Assert.Equal(300m, reservation.TotalPrice);
    }

    [Fact]
    public async Task Delete_UnusedCategory_Returns204AndThenGetReturns404()
    {
        using var admin = await SignInAdminAsync();
        var created = await CreateCategoryAsync(admin, NewName(), 100m);

        var deleted = await admin.DeleteAsync(CategoryUri(created.Id));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var fetched = await admin.GetAsync(CategoryUri(created.Id));
        await AssertProblemCodeAsync(fetched, HttpStatusCode.NotFound, "Catalog.CategoryNotFound");
    }

    [Fact]
    public async Task Delete_CategoryWithCar_Returns409CategoryInUse()
    {
        using var admin = await SignInAdminAsync();
        var category = await CreateCategoryAsync(admin, NewName(), 100m);
        await SeedCarAndCustomerAsync(category.Id);

        var response = await admin.DeleteAsync(CategoryUri(category.Id));

        await AssertProblemCodeAsync(response, HttpStatusCode.Conflict, "Catalog.CategoryInUse");
    }

    private async Task<(long CarId, long CustomerId)> SeedCarAndCustomerAsync(
        long categoryId,
        CarStatus status = CarStatus.Available)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var make = new Make($"Make-{Guid.NewGuid():N}"[..20]);
        dbContext.Makes.Add(make);
        await dbContext.SaveChangesAsync();

        var model = new Model(make.Id, $"Model-{Guid.NewGuid():N}"[..20]);
        dbContext.Models.Add(model);
        await dbContext.SaveChangesAsync();

        var car = new Car(
            $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant(),
            model.Id,
            categoryId,
            Transmission.Manual,
            Drivetrain.Fwd,
            FuelType.Petrol,
            seats: 5,
            mileage: 1_000);
        dbContext.Cars.Add(car);
        await dbContext.SaveChangesAsync();

        if (status != CarStatus.Available)
        {
            var changedBy = await dbContext.Users.Select(user => user.Id).FirstAsync();
            dbContext.CarStatusHistory.Add(
                car.ChangeStatus(status, reason: null, changedBy, DateTimeOffset.UtcNow));
            await dbContext.SaveChangesAsync();
        }

        var customer = await TestUsers.CreateAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            Roles.Customer);

        return (car.Id, customer.Id);
    }

    private async Task<long> InsertReservationAsync(
        long customerId,
        long carId,
        long categoryId,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        decimal dailyRate)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO reservations.reservations (number, customer_id, car_id, category_id, transmission,
                start_at, end_at, daily_rate, penalty_amount, status, created_at)
            VALUES (@number, @customer, @car, @category, 'Manual', @start, @end, @rate, 0, 'Confirmed', @start)
            RETURNING id
            """,
            connection);
        command.Parameters.AddWithValue("number", $"R-TEST-{Guid.NewGuid():N}"[..20]);
        command.Parameters.AddWithValue("customer", customerId);
        command.Parameters.AddWithValue("car", carId);
        command.Parameters.AddWithValue("category", categoryId);
        command.Parameters.AddWithValue("start", startAt);
        command.Parameters.AddWithValue("end", endAt);
        command.Parameters.AddWithValue("rate", dailyRate);

        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<CreatedCategory> CreateCategoryAsync(HttpClient admin, string name, decimal dailyRate)
    {
        var response = await admin.PostAsJsonAsync(CategoriesUri, new { name, dailyRate });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return new CreatedCategory(
            body.RootElement.GetProperty("id").GetInt64(),
            body.RootElement.GetProperty("name").GetString()!);
    }

    private static Uri CategoryUri(long id) => new($"{CategoriesUri.OriginalString}/{id}", UriKind.Relative);

    private static Uri RateUri(long id) => new($"{CategoriesUri.OriginalString}/{id}/rate", UriKind.Relative);

    private static string NewName() => $"Cat-{Guid.NewGuid():N}";

    private static async Task<JsonDocument> GetAsync(HttpClient client, string uri)
    {
        var response = await client.GetAsync(new Uri(uri, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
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

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private sealed record CreatedCategory(long Id, string Name);
}
