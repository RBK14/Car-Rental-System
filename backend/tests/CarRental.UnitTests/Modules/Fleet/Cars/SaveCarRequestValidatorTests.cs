using CarRental.Api.Modules.Fleet.Cars;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Fleet.Cars;

public class SaveCarRequestValidatorTests
{
    private readonly SaveCarRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void Validate_SeatsAtTheLimits_IsValid(int seats)
    {
        Assert.True(_validator.Validate(Valid() with { Seats = seats }).IsValid);
    }

    [Fact]
    public void Validate_ZeroMileage_IsValid()
    {
        Assert.True(_validator.Validate(Valid() with { Mileage = 0 }).IsValid);
    }

    [Fact]
    public void Validate_RegistrationLongOnlyBecauseOfExtraSpaces_IsValid()
    {
        // 16 characters once the runs of spaces are collapsed.
        var request = Valid() with { RegistrationNumber = "  ABCDEFG      12345678  " };

        Assert.True(_validator.Validate(request).IsValid);
    }

    [Theory]
    [InlineData("", "Fleet.RegistrationNumberRequired")]
    [InlineData("   ", "Fleet.RegistrationNumberRequired")]
    [InlineData("ABCDEFGHIJ1234567", "Fleet.RegistrationNumberTooLong")]
    public void Validate_InvalidRegistration_ReturnsCodeForRegistrationField(string registration, string code)
    {
        AssertSingleError(Valid() with { RegistrationNumber = registration }, "registrationNumber", code);
    }

    [Fact]
    public void Validate_MissingTransmission_ReturnsInvalidTransmission()
    {
        AssertSingleError(Valid() with { Transmission = null }, "transmission", "Fleet.InvalidTransmission");
    }

    [Fact]
    public void Validate_TransmissionOutsideTheEnum_ReturnsInvalidTransmission()
    {
        AssertSingleError(Valid() with { Transmission = (Transmission)99 }, "transmission", "Fleet.InvalidTransmission");
    }

    [Fact]
    public void Validate_MissingDrivetrain_ReturnsInvalidDrivetrain()
    {
        AssertSingleError(Valid() with { Drivetrain = null }, "drivetrain", "Fleet.InvalidDrivetrain");
    }

    [Fact]
    public void Validate_FuelTypeOutsideTheEnum_ReturnsInvalidFuelType()
    {
        AssertSingleError(Valid() with { FuelType = (FuelType)99 }, "fuelType", "Fleet.InvalidFuelType");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(-1)]
    public void Validate_SeatsOutOfRange_ReturnsSeatsOutOfRange(int seats)
    {
        AssertSingleError(Valid() with { Seats = seats }, "seats", "Fleet.SeatsOutOfRange");
    }

    [Fact]
    public void Validate_NegativeMileage_ReturnsInvalidMileage()
    {
        AssertSingleError(Valid() with { Mileage = -1 }, "mileage", "Fleet.InvalidMileage");
    }

    [Fact]
    public void Validate_SeveralInvalidFields_ReturnsAnErrorForEach()
    {
        var request = Valid() with { RegistrationNumber = string.Empty, Seats = 0, Mileage = -5 };

        var codes = _validator.Validate(request).ToErrors().Select(error => error.Code);

        Assert.Equal(
            ["Fleet.RegistrationNumberRequired", "Fleet.SeatsOutOfRange", "Fleet.InvalidMileage"],
            codes);
    }

    private static SaveCarRequest Valid() => new(
        "WA 12345",
        ModelId: 1,
        CategoryId: 1,
        Transmission.Manual,
        Drivetrain.Fwd,
        FuelType.Petrol,
        Seats: 5,
        Mileage: 1000,
        EquipmentIds: [1, 2]);

    private void AssertSingleError(SaveCarRequest request, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(request).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
