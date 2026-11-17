using CarRental.Api.Modules.Catalog.Categories;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Catalog.Categories;

public class RenameCategoryRequestValidatorTests
{
    private readonly RenameCategoryRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidName_IsValid()
    {
        Assert.True(_validator.Validate(new RenameCategoryRequest("Kompaktowa")).IsValid);
    }

    [Theory]
    [InlineData("", "Catalog.NameRequired")]
    [InlineData("   ", "Catalog.NameRequired")]
    public void Validate_EmptyName_ReturnsNameRequired(string name, string code)
    {
        var error = Assert.Single(_validator.Validate(new RenameCategoryRequest(name)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_NameTooLong_ReturnsNameTooLong()
    {
        var error = Assert.Single(
            _validator.Validate(new RenameCategoryRequest(new string('a', Category.NameMaxLength + 1))).ToErrors());

        Assert.Equal("Catalog.NameTooLong", error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
