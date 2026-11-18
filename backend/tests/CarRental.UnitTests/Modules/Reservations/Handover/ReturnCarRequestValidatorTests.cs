using CarRental.Api.Modules.Reservations.Handover;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Handover;

public class ReturnCarRequestValidatorTests
{
    private readonly ReturnCarRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        Assert.True(_validator.Validate(new ReturnCarRequest(1_000, 80, "ok", RequiresService: true)).IsValid);
    }

    [Fact]
    public void Validate_MissingMileage_ReturnsMileageRequired()
    {
        AssertSingleError(new ReturnCarRequest(null, 50, null), "mileage", "Reservations.MileageRequired");
    }

    [Fact]
    public void Validate_NoteTooLong_ReturnsNoteTooLong()
    {
        AssertSingleError(
            new ReturnCarRequest(1, 50, new string('a', 1001)),
            "note",
            "Reservations.NoteTooLong");
    }

    private void AssertSingleError(ReturnCarRequest request, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(request).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
