using CarRental.Api.Modules.Fleet.Cars;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Fleet.Cars;

public class ChangeCarStatusRequestValidatorTests
{
    private readonly ChangeCarStatusRequestValidator _validator = new();

    [Theory]
    [InlineData(nameof(CarStatus.Available), null)]
    [InlineData(nameof(CarStatus.Retired), null)]
    [InlineData(nameof(CarStatus.Available), "")]
    [InlineData(nameof(CarStatus.Unavailable), "Service")]
    public void Validate_KnownStatusWithTheReasonItNeeds_IsValid(string status, string? reason)
    {
        Assert.True(_validator.Validate(new ChangeCarStatusRequest(Enum.Parse<CarStatus>(status), reason)).IsValid);
    }

    [Fact]
    public void Validate_LongReasonForAvailable_IsValidBecauseItIsIgnored()
    {
        var request = new ChangeCarStatusRequest(CarStatus.Available, new string('a', 1000));

        Assert.True(_validator.Validate(request).IsValid);
    }

    [Fact]
    public void Validate_ReasonAtMaxLengthAfterTrimming_IsValid()
    {
        var request = new ChangeCarStatusRequest(CarStatus.Unavailable, $"  {new string('a', 500)}  ");

        Assert.True(_validator.Validate(request).IsValid);
    }

    [Fact]
    public void Validate_MissingStatus_ReturnsInvalidStatus()
    {
        AssertSingleError(new ChangeCarStatusRequest(null, null), "status", "Fleet.InvalidStatus");
    }

    [Fact]
    public void Validate_StatusOutsideTheEnum_ReturnsInvalidStatus()
    {
        AssertSingleError(new ChangeCarStatusRequest((CarStatus)99, null), "status", "Fleet.InvalidStatus");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_UnavailableWithoutReason_ReturnsReasonRequired(string? reason)
    {
        AssertSingleError(
            new ChangeCarStatusRequest(CarStatus.Unavailable, reason),
            "reason",
            "Fleet.UnavailableReasonRequired");
    }

    [Fact]
    public void Validate_UnavailableWithTooLongReason_ReturnsReasonTooLong()
    {
        AssertSingleError(
            new ChangeCarStatusRequest(CarStatus.Unavailable, new string('a', 501)),
            "reason",
            "Fleet.UnavailableReasonTooLong");
    }

    private void AssertSingleError(ChangeCarStatusRequest request, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(request).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
