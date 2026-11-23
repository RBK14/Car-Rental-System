using CarRental.Api.Modules.Catalog.Cars;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Catalog.Cars;

public class GetCatalogCarQueryValidatorTests
{
    private static readonly DateTimeOffset From = new(2030, 3, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly GetCatalogCarQueryValidator _validator = new();

    [Fact]
    public void Validate_ReturnAfterPickup_IsValid()
    {
        Assert.True(_validator.Validate(new GetCatalogCarQuery(From, From.AddMinutes(1))).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Validate_ReturnNotAfterPickup_ReturnsInvalidDateRangeForTo(int minutes)
    {
        AssertInvalidDateRange(new GetCatalogCarQuery(From, From.AddMinutes(minutes)));
    }

    [Fact]
    public void Validate_MissingDates_ReturnsInvalidDateRange()
    {
        AssertInvalidDateRange(new GetCatalogCarQuery());
    }

    private void AssertInvalidDateRange(GetCatalogCarQuery query)
    {
        var error = Assert.Single(_validator.Validate(query).ToErrors());

        Assert.Equal("Catalog.InvalidDateRange", error.Code);
        Assert.Equal("to", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
