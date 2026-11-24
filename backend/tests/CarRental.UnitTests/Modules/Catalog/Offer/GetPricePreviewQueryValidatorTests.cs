using CarRental.Api.Modules.Catalog.Offer;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Catalog.Offer;

public class GetPricePreviewQueryValidatorTests
{
    private static readonly DateTimeOffset From = new(2030, 3, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly GetPricePreviewQueryValidator _validator = new();

    [Fact]
    public void Validate_CategoryAndReturnAfterPickup_IsValid()
    {
        Assert.True(_validator.Validate(new GetPricePreviewQuery(1, From, From.AddMinutes(1))).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void Validate_MissingOrNonPositiveCategoryId_ReturnsCategoryIdRequired(long? categoryId)
    {
        var error = Assert.Single(_validator.Validate(new GetPricePreviewQuery(categoryId, From, From.AddDays(1))).ToErrors());

        Assert.Equal("Catalog.CategoryIdRequired", error.Code);
        Assert.Equal("categoryId", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Validate_ReturnNotAfterPickup_ReturnsInvalidDateRangeForTo(int minutes)
    {
        AssertInvalidDateRange(new GetPricePreviewQuery(1, From, From.AddMinutes(minutes)));
    }

    [Fact]
    public void Validate_MissingDates_ReturnsInvalidDateRange()
    {
        AssertInvalidDateRange(new GetPricePreviewQuery(1));
    }

    private void AssertInvalidDateRange(GetPricePreviewQuery query)
    {
        var error = Assert.Single(_validator.Validate(query).ToErrors());

        Assert.Equal("Catalog.InvalidDateRange", error.Code);
        Assert.Equal("to", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
