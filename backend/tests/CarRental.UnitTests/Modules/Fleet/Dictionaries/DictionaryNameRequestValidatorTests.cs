using CarRental.Api.Modules.Fleet.Dictionaries;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Fleet.Dictionaries;

public class DictionaryNameRequestValidatorTests
{
    private readonly DictionaryNameRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidName_IsValid()
    {
        Assert.True(_validator.Validate(new DictionaryNameRequest("Toyota")).IsValid);
    }

    [Theory]
    [InlineData("", "Fleet.DictionaryNameRequired")]
    [InlineData("   ", "Fleet.DictionaryNameRequired")]
    public void Validate_EmptyName_ReturnsDictionaryNameRequired(string name, string code)
    {
        var error = Assert.Single(_validator.Validate(new DictionaryNameRequest(name)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_NameTooLong_ReturnsDictionaryNameTooLong()
    {
        var error = Assert.Single(
            _validator.Validate(new DictionaryNameRequest(new string('a', Make.NameMaxLength + 1))).ToErrors());

        Assert.Equal("Fleet.DictionaryNameTooLong", error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
