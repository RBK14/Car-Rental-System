using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

using CarRental.Api.Infrastructure.Http;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Infrastructure.Persistence.Seeding;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Photos;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Time;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// The demo data seeded with <c>Seed:DemoData=true</c>: reservation scenarios, conflicts, demo accounts, car photos,
/// car statuses and idempotency. Runs against its own database (<see cref="DemoDataApiFactory"/>).
/// </summary>
[Collection(DemoDataApiTestGroup.Name)]
public sealed class DemoDataSeederTests(DemoDataApiFactory factory)
{
    private static readonly Uri ConflictsUri = new($"{ApiEndpoints.StaffPrefix}/conflicts", UriKind.Relative);

    private static readonly Uri LoginUri = new($"{ApiEndpoints.AuthPrefix}/login", UriKind.Relative);

    private static readonly Regex NumberFormat = new(@"^R-\d{4}-\d{6}$", RegexOptions.CultureInvariant);

    public static IEnumerable<object[]> ActiveDemoAccounts() =>
        DemoAccounts.All.Where(account => !account.Locked).Select(account => new object[] { account.Email });

    public static IEnumerable<object[]> SeededRegistrationNumbers() =>
        FleetSeedData.Cars.Select(car => new object[] { car.RegistrationNumber });

    public static IEnumerable<object[]> DemoCarStatuses() =>
    [
        ["DX 120AA", nameof(CarStatus.Unavailable), "Przegląd i wymiana hamulców"],
        ["DX 110AA", nameof(CarStatus.Unavailable), "Naprawa blacharska po kolizji"],
        ["DX 103AA", nameof(CarStatus.Retired), string.Empty],
    ];

    [Fact]
    public async Task Reservations_EveryStatusIsPresent()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var statuses = await dbContext.Reservations.AsNoTracking().Select(reservation => reservation.Status).Distinct()
            .ToListAsync();

        Assert.Equivalent(Enum.GetValues<ReservationStatus>().ToList(), statuses, strict: true);
    }

    [Fact]
    public async Task Reservations_NumberPerStatusMatchesThePlan()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<BusinessCalendar>();

        // The scenarios' statuses do not depend on the time of day, so the plan built now matches the seeded one.
        var plan = DemoReservations.Build(new DemoClock(TimeProvider.System.GetUtcNow(), calendar));
        var expected = plan.GroupBy(scenario => scenario.ExpectedStatus)
            .ToDictionary(group => group.Key, group => group.Count());
        var actual = (await dbContext.Reservations.AsNoTracking()
                .GroupBy(reservation => reservation.Status)
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .ToListAsync())
            .ToDictionary(row => row.Status, row => row.Count);

        Assert.Equal(plan.Count, await dbContext.Reservations.CountAsync());
        Assert.Equivalent(expected, actual, strict: true);
    }

    [Fact]
    public async Task Reservations_NumbersHaveTheYearAndSequenceFormat()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var reservations = await dbContext.Reservations.AsNoTracking().ToListAsync();

        Assert.NotEmpty(reservations);
        Assert.Equal(reservations.Count, reservations.Select(reservation => reservation.Number).Distinct().Count());
        foreach (var reservation in reservations)
        {
            Assert.Matches(NumberFormat, reservation.Number);
            Assert.Equal(
                reservation.CreatedAt.UtcDateTime.Year.ToString(CultureInfo.InvariantCulture),
                reservation.Number.Substring(2, 4));
        }
    }

    [Fact]
    public async Task Conflicts_CoverAllThreeKindsForTheSeededScenarios()
    {
        using var staff = CreateHttpsClient();
        await TestUsers.SignInAsync(staff, factory.Services, Roles.Staff);

        var response = await staff.GetAsync(ConflictsUri);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = body.RootElement.EnumerateArray().Select(item => new
        {
            Kind = item.GetProperty("kind").GetString(),
            Registration = item.GetProperty("car").GetProperty("registrationNumber").GetString(),
            UnavailableReason = item.TryGetProperty("unavailableReason", out var reason) ? reason.GetString() : null,
        }).ToList();

        // Two blocking rentals (the Mazda and DX 101AA), one unavailable car (DX 120AA) and one retired car (DX 103AA).
        Assert.Equal(4, items.Count);
        Assert.Equal(2, items.Count(item => item.Kind == "BlockingRental"));
        Assert.Contains(items, item => item.Kind == "BlockingRental" && item.Registration == "DX 122AA");
        Assert.Contains(items, item => item.Kind == "BlockingRental" && item.Registration == "DX 101AA");
        Assert.Contains(items, item => item.Kind == "CarUnavailable" && item.Registration == "DX 120AA"
            && item.UnavailableReason == "Przegląd i wymiana hamulców");
        Assert.Contains(items, item => item.Kind == "CarRetired" && item.Registration == "DX 103AA");
    }

    [Fact]
    public async Task Replacement_MazdaWithBlockingRentalHasNoReplacementCar()
    {
        var reservationId = await ConfirmedReservationIdAsync("DX 122AA");
        using var staff = CreateHttpsClient();
        await TestUsers.SignInAsync(staff, factory.Services, Roles.Staff);

        var response = await staff.GetAsync(ReplacementCarsUri(reservationId));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(0, body.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task Replacement_CarBlockedByLateReturnHasReplacementCars()
    {
        var reservationId = await ConfirmedReservationIdAsync("DX 101AA");
        using var staff = CreateHttpsClient();
        await TestUsers.SignInAsync(staff, factory.Services, Roles.Staff);

        var response = await staff.GetAsync(ReplacementCarsUri(reservationId));

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Accounts_ExistWithRoleAndDetails()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var account in DemoAccounts.All)
        {
            var user = await userManager.FindByEmailAsync(account.Email);

            Assert.NotNull(user);
            Assert.True(user.EmailConfirmed, account.Email);
            Assert.Equal(account.FirstName, user.FirstName);
            Assert.Equal(account.LastName, user.LastName);
            Assert.Equal(account.PhoneNumber, user.PhoneNumber);
            Assert.True(await userManager.IsInRoleAsync(user, account.Role), account.Email);
            Assert.Equal(account.Locked, AccountLock.IsLockedByAdministrator(user));
        }
    }

    [Theory]
    [MemberData(nameof(ActiveDemoAccounts))]
    public async Task Accounts_ActiveOnesSignInThroughTheLoginEndpoint(string email)
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(LoginUri, new LoginRequest(email, DemoDataApiFactory.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Accounts_LockedOneCannotSignIn()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            LoginUri,
            new LoginRequest(DemoAccounts.Locked, DemoDataApiFactory.Password));

        await ReservationTestData.AssertProblemCodeAsync(response, HttpStatusCode.Unauthorized, "Identity.AccountLocked");
    }

    [Theory]
    [MemberData(nameof(SeededRegistrationNumbers))]
    public async Task Photos_EverySeededCarHasAPhotoThatIsServed(string registration)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var car = await dbContext.Cars.AsNoTracking().SingleAsync(candidate => candidate.RegistrationNumber == registration);

        Assert.NotNull(car.PhotoPath);
        var file = Path.Combine(factory.PhotoStoragePath, car.PhotoPath.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(file), file);

        using var client = factory.CreateClient();
        var response = await client.GetAsync(new Uri(CarPhotoStorage.ToUrl(car.PhotoPath)!, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [MemberData(nameof(DemoCarStatuses))]
    public async Task CarStatuses_AreSetWithHistory(string registration, string statusName, string reason)
    {
        var status = Enum.Parse<CarStatus>(statusName);
        var expectedReason = reason.Length == 0 ? null : reason;
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var car = await dbContext.Cars.AsNoTracking().SingleAsync(candidate => candidate.RegistrationNumber == registration);

        Assert.Equal(status, car.Status);
        Assert.Equal(expectedReason, car.UnavailableReason);

        var entry = Assert.Single(
            await dbContext.CarStatusHistory.AsNoTracking()
                .Where(history => history.CarId == car.Id && history.ToStatus == status)
                .ToListAsync());
        Assert.Equal(CarStatus.Available, entry.FromStatus);
        Assert.Equal(expectedReason, entry.Reason);
        Assert.True(entry.ChangedAt <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Mileage_OfEveryCarIsAtLeastItsLastReturnProtocol()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var reservations = await dbContext.Reservations.AsNoTracking().Include(reservation => reservation.HandoverProtocols)
            .ToListAsync();
        var cars = await dbContext.Cars.AsNoTracking().ToDictionaryAsync(car => car.Id);
        var lastReturn = reservations
            .SelectMany(reservation => reservation.HandoverProtocols
                .Where(protocol => protocol.Kind == HandoverKind.Return)
                .Select(protocol => (reservation.CarId, protocol.Mileage)))
            .GroupBy(entry => entry.CarId)
            .ToDictionary(group => group.Key, group => group.Max(entry => entry.Mileage));

        Assert.NotEmpty(lastReturn);
        foreach (var (carId, mileage) in lastReturn)
        {
            Assert.True(cars[carId].Mileage >= mileage, $"Car {cars[carId].RegistrationNumber} is below its last return.");
        }
    }

    [Fact]
    public async Task Seeding_RunTwice_ChangesNothing()
    {
        var before = await SnapshotAsync();

        await DatabaseSeeder.SeedAsync(factory.Services);

        Assert.Equal(before, await SnapshotAsync());
    }

    private async Task<long> ConfirmedReservationIdAsync(string registration)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var car = await dbContext.Cars.AsNoTracking().SingleAsync(candidate => candidate.RegistrationNumber == registration);

        return await dbContext.Reservations.AsNoTracking()
            .Where(reservation => reservation.CarId == car.Id && reservation.Status == ReservationStatus.Confirmed)
            .Select(reservation => reservation.Id)
            .SingleAsync();
    }

    /// <summary>
    /// The session cookie is Secure, so a client that signs in needs an https base address (as in the other tests).
    /// </summary>
    private HttpClient CreateHttpsClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static Uri ReplacementCarsUri(long reservationId) =>
        new($"{ApiEndpoints.StaffPrefix}/reservations/{reservationId}/replacement-cars", UriKind.Relative);

    private async Task<Snapshot> SnapshotAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emails = DemoAccounts.All.Select(account => account.Email).ToList();

        var reservations = await dbContext.Reservations.AsNoTracking()
            .Include(reservation => reservation.Payments)
            .Include(reservation => reservation.HandoverProtocols)
            .Include(reservation => reservation.History)
            .OrderBy(reservation => reservation.Number)
            .ToListAsync();

        return new Snapshot(
            string.Join(",", reservations.Select(reservation => reservation.Number)),
            reservations.Sum(reservation => reservation.Payments.Count),
            reservations.Sum(reservation => reservation.HandoverProtocols.Count),
            reservations.Sum(reservation => reservation.History.Count),
            await dbContext.CarStatusHistory.CountAsync(),
            await dbContext.Cars.CountAsync(car => car.PhotoPath != null),
            await dbContext.Users.CountAsync(user => emails.Contains(user.Email!)));
    }

    private sealed record Snapshot(
        string ReservationNumbers,
        int Payments,
        int HandoverProtocols,
        int ReservationHistory,
        int CarStatusHistory,
        int CarsWithPhoto,
        int DemoAccounts);
}
