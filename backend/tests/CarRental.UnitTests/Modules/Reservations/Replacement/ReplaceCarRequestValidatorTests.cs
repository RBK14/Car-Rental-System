using CarRental.Api.Modules.Reservations.Replacement;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Replacement;

public class ReplaceCarRequestValidatorTests
{
    private readonly ReplaceCarRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        Assert.True(_validator.Validate(new ReplaceCarRequest(1)).IsValid);
    }

    [Fact]
    public void Validate_MissingCarId_ReturnsCarIdRequired()
    {
        var error = Assert.Single(_validator.Validate(new ReplaceCarRequest(null)).ToErrors());

        Assert.Equal("Reservations.CarIdRequired", error.Code);
        Assert.Equal("carId", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
