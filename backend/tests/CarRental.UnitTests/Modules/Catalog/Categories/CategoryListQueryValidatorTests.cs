using CarRental.Api.Modules.Catalog.Categories;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Catalog.Categories;

public class CategoryListQueryValidatorTests
{
    private readonly CategoryListQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new CategoryListQuery()).IsValid);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("-name")]
    [InlineData("dailyRate")]
    [InlineData("-dailyRate")]
    [InlineData("name,dailyRate")]
    [InlineData("-dailyRate,name")]
    public void Validate_KnownSortFields_IsValid(string sort)
    {
        Assert.True(_validator.Validate(new CategoryListQuery(Sort: sort)).IsValid);
    }

    [Fact]
    public void Validate_UnknownSortField_ReturnsInvalidSortForSortField()
    {
        var error = Assert.Single(_validator.Validate(new CategoryListQuery(Sort: "id")).ToErrors());

        Assert.Equal("Paging.InvalidSort", error.Code);
        Assert.Equal("sort", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
