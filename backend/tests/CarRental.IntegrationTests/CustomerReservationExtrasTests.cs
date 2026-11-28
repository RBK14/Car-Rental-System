using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Customer reservation tabs (counts and the group filter), the car and history in the reservation details, and the
/// reservation stats of <see cref="ICustomerReservations"/> (CRS-112).
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CustomerReservationExtrasTests(CarRentalApiFactory factory)
{
    private static readonly Uri MineUri = new($"{ApiEndpoints.CustomerReservationsPrefix}/mine", UriKind.Relative);
    private static readonly Uri CountsUri = new($"{ApiEndpoints.CustomerReservationsPrefix}/mine/counts", UriKind.Relative);

    [Fact]
    public async Task Counts_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(CountsUri);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.Admin)]
    public async Task Counts_ForNonCustomer_Returns403(string role)
    {
        using var client = CreateClient();
        await TestUsers.SignInAsync(client, factory.Services, role);

        var response = await client.GetAsync(CountsUri);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Counts_NewCustomer_ReturnsZeros()
    {
        var (client, _) = await SignInCustomerAsync();
        using var customer = client;

        var counts = await GetJsonAsync(customer, CountsUri);

        Assert.Equal(0, counts.GetProperty("active").GetInt32());
        Assert.Equal(0, counts.GetProperty("history").GetInt32());
        Assert.Equal(0, counts.GetProperty("cancelled").GetInt32());
    }

    [Fact]
    public async Task Counts_AddUpTheStatusesOfEachTabForTheSignedInCustomerOnly()
    {
        var (client, customerId) = await SignInCustomerAsync();
        using var customer = client;
        await InsertOneReservationPerStatusAsync(customerId);
        var (otherClient, otherId) = await SignInCustomerAsync();
        otherClient.Dispose();
        await InsertReservationAsync(otherId, ReservationStatus.Confirmed);

        var counts = await GetJsonAsync(customer, CountsUri);

        Assert.Equal(4, counts.GetProperty("active").GetInt32());
        Assert.Equal(2, counts.GetProperty("history").GetInt32());
        Assert.Equal(1, counts.GetProperty("cancelled").GetInt32());
    }

    [Theory]
    [InlineData("Active", new[] { "PendingPayment", "Confirmed", "CarIssued", "LateReturn" })]
    [InlineData("History", new[] { "Completed", "NoShow" })]
    [InlineData("Cancelled", new[] { "Cancelled" })]
    public async Task ListMine_Group_ReturnsOnlyTheStatusesOfTheTab(string group, string[] statuses)
    {
        var (client, customerId) = await SignInCustomerAsync();
        using var customer = client;
        await InsertOneReservationPerStatusAsync(customerId);

        var page = await GetJsonAsync(customer, new Uri($"{MineUri}?group={group}", UriKind.Relative));

        var listed = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("status").GetString());
        Assert.Equal(statuses.Order(), listed.Order());
        Assert.Equal(statuses.Length, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task ListMine_GroupAndStatus_AreCombined()
    {
        var (client, customerId) = await SignInCustomerAsync();
        using var customer = client;
        await InsertOneReservationPerStatusAsync(customerId);

        var inGroup = await GetJsonAsync(customer, new Uri($"{MineUri}?group=Active&status=Confirmed", UriKind.Relative));
        var outsideGroup = await GetJsonAsync(customer, new Uri($"{MineUri}?group=History&status=Confirmed", UriKind.Relative));

        Assert.Equal("Confirmed", Assert.Single(inGroup.GetProperty("items").EnumerateArray()).GetProperty("status").GetString());
        Assert.Equal(0, outsideGroup.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task ListMine_UnknownGroup_ReturnsInvalidGroup()
    {
        var (client, _) = await SignInCustomerAsync();
        using var customer = client;

        var response = await customer.GetAsync(new Uri($"{MineUri}?group=99", UriKind.Relative));

        var codes = await ReservationTestData.ValidationCodesAsync(response);
        Assert.Equal(["Reservations.InvalidGroup"], codes["group"]);
    }

    [Fact]
    public async Task Details_ShowTheAssignedCarWithoutStaffData()
    {
        var (client, customerId) = await SignInCustomerAsync();
        using var customer = client;
        var car = await ReservationTestData.InsertAvailableCarAsync(factory, transmission: Transmission.Automatic);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var reservationId = await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed,
            customerId: customerId);

        var details = await GetJsonAsync(customer, DetailsUri(reservationId));

        var assigned = details.GetProperty("car");
        Assert.Equal(car.Id, assigned.GetProperty("id").GetInt64());
        Assert.StartsWith("Make ", assigned.GetProperty("make").GetString(), StringComparison.Ordinal);
        Assert.StartsWith("Model ", assigned.GetProperty("model").GetString(), StringComparison.Ordinal);
        Assert.Equal(car.CategoryId, assigned.GetProperty("categoryId").GetInt64());
        Assert.StartsWith("Category ", assigned.GetProperty("category").GetString(), StringComparison.Ordinal);
        Assert.Equal("Automatic", assigned.GetProperty("transmission").GetString());
        Assert.Equal(JsonValueKind.Null, assigned.GetProperty("photoUrl").ValueKind);
        Assert.False(assigned.TryGetProperty("registrationNumber", out _));
        Assert.False(assigned.TryGetProperty("mileage", out _));
    }

    [Fact]
    public async Task Details_KeepTheFieldsOfTheReservation()
    {
        var (client, _) = await SignInCustomerAsync();
        using var customer = client;
        var reservationId = await CreateAndPayAsync(customer);

        var details = await GetJsonAsync(customer, DetailsUri(reservationId));

        Assert.Equal(reservationId, details.GetProperty("id").GetInt64());
        Assert.Equal("Confirmed", details.GetProperty("status").GetString());
        Assert.Equal(0m, details.GetProperty("balance").GetDecimal());
        Assert.Equal(details.GetProperty("carId").GetInt64(), details.GetProperty("car").GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Details_ShowTheHistoryOfOperationsOldestFirst()
    {
        var (client, _) = await SignInCustomerAsync();
        using var customer = client;
        var reservationId = await CreateAndPayAsync(customer);

        var details = await GetJsonAsync(customer, DetailsUri(reservationId));

        var history = details.GetProperty("history").EnumerateArray().ToList();
        Assert.Equal(2, history.Count);
        Assert.Equal("Created", history[0].GetProperty("event").GetString());
        Assert.Equal(JsonValueKind.Null, history[0].GetProperty("fromStatus").ValueKind);
        Assert.Equal("PendingPayment", history[0].GetProperty("toStatus").GetString());
        Assert.Equal("Paid", history[1].GetProperty("event").GetString());
        Assert.Equal("PendingPayment", history[1].GetProperty("fromStatus").GetString());
        Assert.Equal("Confirmed", history[1].GetProperty("toStatus").GetString());
        Assert.True(history[0].GetProperty("changedAt").GetDateTimeOffset() <= history[1].GetProperty("changedAt").GetDateTimeOffset());
        Assert.False(history[0].TryGetProperty("changedBy", out _));
        Assert.False(history[0].TryGetProperty("note", out _));
    }

    [Fact]
    public async Task Details_RetiredCar_IsStillShown()
    {
        var (client, customerId) = await SignInCustomerAsync();
        using var customer = client;
        var reservationId = await InsertReservationAsync(customerId, ReservationStatus.Completed);
        var carId = (await GetJsonAsync(customer, DetailsUri(reservationId))).GetProperty("carId").GetInt64();
        await ReservationTestData.SetCarStatusAsync(factory, carId, CarStatus.Retired);

        var details = await GetJsonAsync(customer, DetailsUri(reservationId));

        Assert.Equal(carId, details.GetProperty("car").GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Details_SomeoneElsesReservation_Returns404()
    {
        var (ownerClient, ownerId) = await SignInCustomerAsync();
        ownerClient.Dispose();
        var reservationId = await InsertReservationAsync(ownerId, ReservationStatus.Confirmed);
        var (client, _) = await SignInCustomerAsync();
        using var other = client;

        var response = await other.GetAsync(DetailsUri(reservationId));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.NotFound, "Reservations.NotFound");
    }

    [Fact]
    public async Task GetStats_CountsEveryReservationAndTakesTheLatestCreationTime()
    {
        var (first, firstId) = await SignInCustomerAsync();
        first.Dispose();
        var (second, secondId) = await SignInCustomerAsync();
        second.Dispose();
        var (third, withoutReservationsId) = await SignInCustomerAsync();
        third.Dispose();
        var earlier = new DateTimeOffset(2037, 1, 10, 9, 0, 0, TimeSpan.Zero);
        var latest = new DateTimeOffset(2037, 5, 20, 9, 0, 0, TimeSpan.Zero);

        // The test data writes created_at = start_at.
        await InsertReservationAsync(firstId, ReservationStatus.Completed, earlier);
        await InsertReservationAsync(firstId, ReservationStatus.Cancelled, latest);
        await InsertReservationAsync(firstId, ReservationStatus.Confirmed, earlier.AddDays(30));
        await InsertReservationAsync(secondId, ReservationStatus.PendingPayment, earlier);

        await using var scope = factory.Services.CreateAsyncScope();
        var stats = await scope.ServiceProvider.GetRequiredService<ICustomerReservations>()
            .GetStatsAsync([firstId, secondId, withoutReservationsId], CancellationToken.None);

        // The unpaid completed rental (2 days x 129 PLN) is the only debt; cancelled and pending ones are not (CRS-118).
        Assert.Equal(new CustomerReservationStats(3, latest, 258m), stats[firstId]);
        Assert.Equal(new CustomerReservationStats(1, earlier, 0m), stats[secondId]);
        Assert.False(stats.ContainsKey(withoutReservationsId));
    }

    [Fact]
    public async Task GetStats_NoCustomers_ReturnsEmpty()
    {
        await using var scope = factory.Services.CreateAsyncScope();

        var stats = await scope.ServiceProvider.GetRequiredService<ICustomerReservations>()
            .GetStatsAsync([], CancellationToken.None);

        Assert.Empty(stats);
    }

    private async Task InsertOneReservationPerStatusAsync(long customerId)
    {
        foreach (var status in Enum.GetValues<ReservationStatus>())
        {
            await InsertReservationAsync(customerId, status);
        }
    }

    /// <summary>A reservation of a new car, so reservations of one customer never overlap on a car.</summary>
    private async Task<long> InsertReservationAsync(
        long customerId,
        ReservationStatus status,
        DateTimeOffset? startAt = null)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var start = startAt ?? ReservationTestData.NewTerm().StartAt;

        return await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), start, start.AddDays(2), status,
            customerId: customerId);
    }

    private async Task<long> CreateAndPayAsync(HttpClient customer)
    {
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        var (startAt, endAt) = ReservationTestData.NewTerm();
        var created = await customer.PostAsJsonAsync(
            ReservationTestData.ReservationsUri,
            ReservationTestData.NewCreateBody(car.Id, startAt, endAt));
        created.EnsureSuccessStatusCode();
        var reservationId = JsonElement.Parse(await created.Content.ReadAsStringAsync()).GetProperty("id").GetInt64();

        var paid = await customer.PostAsync(
            new Uri($"{ApiEndpoints.CustomerReservationsPrefix}/{reservationId}/pay", UriKind.Relative),
            content: null);
        paid.EnsureSuccessStatusCode();

        return reservationId;
    }

    private static Uri DetailsUri(long id) =>
        new($"{ApiEndpoints.CustomerReservationsPrefix}/{id}", UriKind.Relative);

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, Uri uri)
    {
        var response = await client.GetAsync(uri);
        response.EnsureSuccessStatusCode();

        return JsonElement.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<(HttpClient Client, long CustomerId)> SignInCustomerAsync()
    {
        var client = CreateClient();
        var user = await TestUsers.SignInAsync(client, factory.Services, Roles.Customer);

        return (client, user.Id);
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
