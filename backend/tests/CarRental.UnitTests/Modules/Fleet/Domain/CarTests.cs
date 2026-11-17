using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.UnitTests.Modules.Fleet.Domain;

public class CarTests
{
    private static readonly DateTimeOffset ChangedAt = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void New_IsAvailableWithoutReasonAndPhoto()
    {
        var car = NewCar();

        Assert.Equal(CarStatus.Available, car.Status);
        Assert.Null(car.UnavailableReason);
        Assert.Null(car.PhotoPath);
    }

    [Fact]
    public void ChangeStatus_ToUnavailable_StoresTheReasonAndReturnsTheHistoryEntry()
    {
        var car = NewCar();

        var entry = car.ChangeStatus(CarStatus.Unavailable, "Service", changedBy: 7, ChangedAt);

        Assert.Equal(CarStatus.Unavailable, car.Status);
        Assert.Equal("Service", car.UnavailableReason);
        Assert.Equal(CarStatus.Available, entry.FromStatus);
        Assert.Equal(CarStatus.Unavailable, entry.ToStatus);
        Assert.Equal("Service", entry.Reason);
        Assert.Equal(7, entry.ChangedBy);
        Assert.Equal(ChangedAt, entry.ChangedAt);
    }

    [Theory]
    [InlineData(nameof(CarStatus.Available))]
    [InlineData(nameof(CarStatus.Retired))]
    public void ChangeStatus_ToOtherStatus_ClearsAndIgnoresTheReason(string statusName)
    {
        var status = Enum.Parse<CarStatus>(statusName);
        var car = NewCar();
        car.ChangeStatus(CarStatus.Unavailable, "Service", changedBy: 7, ChangedAt);

        var entry = car.ChangeStatus(status, "Ignored", changedBy: 7, ChangedAt.AddHours(1));

        Assert.Equal(status, car.Status);
        Assert.Null(car.UnavailableReason);
        Assert.Equal(CarStatus.Unavailable, entry.FromStatus);
        Assert.Null(entry.Reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ChangeStatus_ToUnavailableWithoutReason_ThrowsAndKeepsTheStatus(string? reason)
    {
        var car = NewCar();

        Assert.ThrowsAny<ArgumentException>(() => car.ChangeStatus(CarStatus.Unavailable, reason, changedBy: 7, ChangedAt));
        Assert.Equal(CarStatus.Available, car.Status);
    }

    [Fact]
    public void Update_ReplacesTheDataButNotTheStatusOrPhoto()
    {
        var car = NewCar();
        car.ChangeStatus(CarStatus.Unavailable, "Service", changedBy: 7, ChangedAt);
        car.SetPhoto("cars/photo.png");

        car.Update("KR 999", modelId: 3, categoryId: 4, Transmission.Automatic, Drivetrain.Awd, FuelType.Electric, seats: 2, mileage: 77);

        Assert.Equal("KR 999", car.RegistrationNumber);
        Assert.Equal(3, car.ModelId);
        Assert.Equal(4, car.CategoryId);
        Assert.Equal(Transmission.Automatic, car.Transmission);
        Assert.Equal(Drivetrain.Awd, car.Drivetrain);
        Assert.Equal(FuelType.Electric, car.FuelType);
        Assert.Equal(2, car.Seats);
        Assert.Equal(77, car.Mileage);
        Assert.Equal(CarStatus.Unavailable, car.Status);
        Assert.Equal("cars/photo.png", car.PhotoPath);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void SetPhoto_BlankPath_Throws(string photoPath)
    {
        Assert.ThrowsAny<ArgumentException>(() => NewCar().SetPhoto(photoPath));
    }

    [Fact]
    public void RecordMileage_WhenHigher_UpdatesAndReturnsTrue()
    {
        var car = NewCar();

        Assert.True(car.RecordMileage(150));
        Assert.Equal(150, car.Mileage);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(50)]
    public void RecordMileage_WhenEqualOrLower_LeavesUnchanged(int mileage)
    {
        var car = NewCar();

        Assert.False(car.RecordMileage(mileage));
        Assert.Equal(100, car.Mileage);
    }

    private static Car NewCar() =>
        new("WA 12345", modelId: 1, categoryId: 2, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, seats: 5, mileage: 100);
}
