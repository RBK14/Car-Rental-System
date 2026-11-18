using CarRental.Api.Modules.Reservations;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CarRental.IntegrationTests;

/// <summary>
/// Public <see cref="IRentalStatus"/> port: derived Reserved, Rented and LateReturn.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class RentalStatusTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Get_EmptyCarIds_ReturnsEmpty()
    {
        var day = new DateTimeOffset(2040, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await using var timed = WithClock(new FakeTimeProvider(day.AddHours(12)));
        await using var scope = timed.Services.CreateAsyncScope();
        var rentalStatus = scope.ServiceProvider.GetRequiredService<IRentalStatus>();

        var result = await rentalStatus.GetAsync([], day, day.AddDays(1), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Get_PendingOrConfirmedInWindow_IsReserved()
    {
        var day = new DateTimeOffset(2040, 2, 1, 0, 0, 0, TimeSpan.Zero);
        var startAt = day.AddHours(10);
        var endAt = startAt.AddDays(2);
        var clock = new FakeTimeProvider(day.AddHours(8));
        await using var timed = WithClock(clock);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.Confirmed);

        await using var scope = timed.Services.CreateAsyncScope();
        var rentalStatus = scope.ServiceProvider.GetRequiredService<IRentalStatus>();

        var result = await rentalStatus.GetAsync([car.Id], day, day.AddDays(1), CancellationToken.None);

        Assert.Equal(RentalStatus.Reserved, Assert.Single(result, pair => pair.Key == car.Id).Value);
    }

    [Fact]
    public async Task Get_CarIssuedBeforeEnd_IsRented()
    {
        var day = new DateTimeOffset(2040, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var startAt = day.AddHours(-2);
        var endAt = day.AddHours(20);
        var clock = new FakeTimeProvider(day.AddHours(12));
        await using var timed = WithClock(clock);

        var car = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, car.Id, car.CategoryId, car.Transmission.ToString(), startAt, endAt, ReservationStatus.CarIssued);

        await using var scope = timed.Services.CreateAsyncScope();
        var rentalStatus = scope.ServiceProvider.GetRequiredService<IRentalStatus>();

        var result = await rentalStatus.GetAsync([car.Id], day, day.AddDays(1), CancellationToken.None);

        Assert.Equal(RentalStatus.Rented, Assert.Single(result, pair => pair.Key == car.Id).Value);
    }

    [Fact]
    public async Task Get_LateReturnOrOverdueIssued_IsLateReturn()
    {
        var day = new DateTimeOffset(2040, 4, 1, 0, 0, 0, TimeSpan.Zero);
        var startAt = day.AddDays(-3);
        var endAt = day.AddHours(-1);
        var clock = new FakeTimeProvider(day.AddHours(12));
        await using var timed = WithClock(clock);

        var lateCar = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, lateCar.Id, lateCar.CategoryId, lateCar.Transmission.ToString(),
            startAt, endAt, ReservationStatus.LateReturn);

        var overdueCar = await ReservationTestData.InsertAvailableCarAsync(factory);
        await ReservationTestData.InsertReservationAsync(
            factory, overdueCar.Id, overdueCar.CategoryId, overdueCar.Transmission.ToString(),
            startAt, endAt, ReservationStatus.CarIssued);

        await using var scope = timed.Services.CreateAsyncScope();
        var rentalStatus = scope.ServiceProvider.GetRequiredService<IRentalStatus>();

        var result = await rentalStatus.GetAsync(
            [lateCar.Id, overdueCar.Id], day, day.AddDays(1), CancellationToken.None);

        Assert.Equal(RentalStatus.LateReturn, result[lateCar.Id]);
        Assert.Equal(RentalStatus.LateReturn, result[overdueCar.Id]);
    }

    [Fact]
    public async Task Get_AvailableCarWithoutReservation_IsOmitted()
    {
        var day = new DateTimeOffset(2040, 5, 1, 0, 0, 0, TimeSpan.Zero);
        await using var timed = WithClock(new FakeTimeProvider(day.AddHours(12)));
        var car = await ReservationTestData.InsertAvailableCarAsync(factory);

        await using var scope = timed.Services.CreateAsyncScope();
        var rentalStatus = scope.ServiceProvider.GetRequiredService<IRentalStatus>();

        var result = await rentalStatus.GetAsync([car.Id], day, day.AddDays(1), CancellationToken.None);

        Assert.False(result.ContainsKey(car.Id));
    }

    private WebApplicationFactory<Program> WithClock(FakeTimeProvider clock) =>
        factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));
}
