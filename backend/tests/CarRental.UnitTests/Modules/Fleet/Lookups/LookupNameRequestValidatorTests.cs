using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Fleet.Lookups;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Fleet.Lookups;

public class LookupNameRequestValidatorTests
{
    private readonly LookupNameRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidName_IsValid()
    {
        Assert.True(_validator.Validate(new LookupNameRequest("Toyota")).IsValid);
    }

    [Theory]
    [InlineData("", "Fleet.LookupNameRequired")]
    [InlineData("   ", "Fleet.LookupNameRequired")]
    public void Validate_EmptyName_ReturnsLookupNameRequired(string name, string code)
    {
        var error = Assert.Single(_validator.Validate(new LookupNameRequest(name)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_NameTooLong_ReturnsLookupNameTooLong()
    {
        var error = Assert.Single(
            _validator.Validate(new LookupNameRequest(new string('a', Make.NameMaxLength + 1))).ToErrors());

        Assert.Equal("Fleet.LookupNameTooLong", error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
