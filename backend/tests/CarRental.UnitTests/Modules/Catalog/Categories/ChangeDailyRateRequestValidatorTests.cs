using CarRental.Api.Modules.Catalog.Categories;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Catalog.Categories;

public class ChangeDailyRateRequestValidatorTests
{
    private readonly ChangeDailyRateRequestValidator _validator = new();

    public static TheoryData<decimal?, string> InvalidRates => new()
    {
        { null, "Catalog.DailyRateRequired" },
        { 0m, "Catalog.InvalidDailyRate" },
        { -5m, "Catalog.InvalidDailyRate" },
        { 10_000.01m, "Catalog.InvalidDailyRate" },
        { 1.001m, "Catalog.InvalidDailyRate" },
    };

    [Theory]
    [InlineData(0.01)]
    [InlineData(10_000)]
    public void Validate_ValidRate_IsValid(decimal dailyRate)
    {
        Assert.True(_validator.Validate(new ChangeDailyRateRequest(dailyRate)).IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidRates))]
    public void Validate_InvalidRate_ReturnsExpectedCode(decimal? dailyRate, string code)
    {
        var error = Assert.Single(_validator.Validate(new ChangeDailyRateRequest(dailyRate)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal("dailyRate", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
