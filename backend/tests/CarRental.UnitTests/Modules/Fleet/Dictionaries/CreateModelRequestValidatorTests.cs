using CarRental.Api.Modules.Fleet.Dictionaries;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Fleet.Dictionaries;

public class CreateModelRequestValidatorTests
{
    private readonly CreateModelRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        Assert.True(_validator.Validate(new CreateModelRequest(1, "Corolla")).IsValid);
    }

    [Fact]
    public void Validate_MissingMakeId_ReturnsMakeRequired()
    {
        var error = Assert.Single(_validator.Validate(new CreateModelRequest(null, "Corolla")).ToErrors());

        Assert.Equal("Fleet.MakeRequired", error.Code);
        Assert.Equal("makeId", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Theory]
    [InlineData("", "Fleet.DictionaryNameRequired")]
    [InlineData("   ", "Fleet.DictionaryNameRequired")]
    public void Validate_EmptyName_ReturnsDictionaryNameRequired(string name, string code)
    {
        var error = Assert.Single(_validator.Validate(new CreateModelRequest(1, name)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_NameTooLong_ReturnsDictionaryNameTooLong()
    {
        var error = Assert.Single(
            _validator.Validate(new CreateModelRequest(1, new string('a', Model.NameMaxLength + 1))).ToErrors());

        Assert.Equal("Fleet.DictionaryNameTooLong", error.Code);
        Assert.Equal("name", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
