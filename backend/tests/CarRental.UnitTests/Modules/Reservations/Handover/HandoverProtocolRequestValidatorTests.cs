using CarRental.Api.Modules.Reservations.Handover;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Handover;

public class HandoverProtocolRequestValidatorTests
{
    private readonly HandoverProtocolRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        Assert.True(_validator.Validate(new HandoverProtocolRequest(1_000, 80, "ok")).IsValid);
    }

    [Fact]
    public void Validate_MissingMileage_ReturnsMileageRequired()
    {
        AssertSingleError(new HandoverProtocolRequest(null, 50, null), "mileage", "Reservations.MileageRequired");
    }

    [Fact]
    public void Validate_NegativeMileage_ReturnsInvalidMileage()
    {
        AssertSingleError(new HandoverProtocolRequest(-1, 50, null), "mileage", "Reservations.InvalidMileage");
    }

    [Fact]
    public void Validate_MissingEnergyLevel_ReturnsEnergyLevelRequired()
    {
        AssertSingleError(new HandoverProtocolRequest(1, null, null), "energyLevel", "Reservations.EnergyLevelRequired");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Validate_EnergyLevelOutOfRange_ReturnsInvalidEnergyLevel(int energyLevel)
    {
        AssertSingleError(
            new HandoverProtocolRequest(1, energyLevel, null),
            "energyLevel",
            "Reservations.InvalidEnergyLevel");
    }

    [Fact]
    public void Validate_NoteTooLong_ReturnsNoteTooLong()
    {
        AssertSingleError(
            new HandoverProtocolRequest(1, 50, new string('a', 1001)),
            "note",
            "Reservations.NoteTooLong");
    }

    private void AssertSingleError(HandoverProtocolRequest request, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(request).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
