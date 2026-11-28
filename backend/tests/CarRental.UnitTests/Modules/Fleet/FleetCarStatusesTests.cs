using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations;

namespace CarRental.UnitTests.Modules.Fleet;

public class FleetCarStatusesTests
{
    [Theory]
    // Without a derived status the stored one is shown.
    [InlineData(nameof(CarStatus.Available), null, nameof(FleetCarStatus.Available))]
    [InlineData(nameof(CarStatus.Unavailable), null, nameof(FleetCarStatus.Unavailable))]
    [InlineData(nameof(CarStatus.Retired), null, nameof(FleetCarStatus.Retired))]
    // A car at a customer shows that, even when marked unavailable meanwhile.
    [InlineData(nameof(CarStatus.Available), nameof(RentalStatus.Rented), nameof(FleetCarStatus.Rented))]
    [InlineData(nameof(CarStatus.Unavailable), nameof(RentalStatus.Rented), nameof(FleetCarStatus.Rented))]
    [InlineData(nameof(CarStatus.Available), nameof(RentalStatus.LateReturn), nameof(FleetCarStatus.LateReturn))]
    [InlineData(nameof(CarStatus.Unavailable), nameof(RentalStatus.LateReturn), nameof(FleetCarStatus.LateReturn))]
    // A reservation shows only on an available car.
    [InlineData(nameof(CarStatus.Available), nameof(RentalStatus.Reserved), nameof(FleetCarStatus.Reserved))]
    [InlineData(nameof(CarStatus.Unavailable), nameof(RentalStatus.Reserved), nameof(FleetCarStatus.Unavailable))]
    // A retired car stays retired.
    [InlineData(nameof(CarStatus.Retired), nameof(RentalStatus.Reserved), nameof(FleetCarStatus.Retired))]
    [InlineData(nameof(CarStatus.Retired), nameof(RentalStatus.Rented), nameof(FleetCarStatus.Retired))]
    [InlineData(nameof(CarStatus.Retired), nameof(RentalStatus.LateReturn), nameof(FleetCarStatus.Retired))]
    public void Resolve_CombinesTheStoredAndTheDerivedStatus(string stored, string? rental, string expected)
    {
        var result = FleetCarStatuses.Resolve(
            Enum.Parse<CarStatus>(stored),
            rental is null ? null : Enum.Parse<RentalStatus>(rental));

        Assert.Equal(Enum.Parse<FleetCarStatus>(expected), result);
    }
}
