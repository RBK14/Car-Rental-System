using CarRental.Api.Modules.Catalog.Categories;
using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Catalog.Categories;

public class CreateCategoryRequestValidatorTests
{
    private readonly CreateCategoryRequestValidator _validator = new();

    public static TheoryData<string, object?, string> InvalidFields => new()
    {
        { "name", "", "Catalog.NameRequired" },
        { "name", "   ", "Catalog.NameRequired" },
        { "name", new string('a', Category.NameMaxLength + 1), "Catalog.NameTooLong" },

        { "dailyRate", null, "Catalog.DailyRateRequired" },
        { "dailyRate", 0m, "Catalog.InvalidDailyRate" },
        { "dailyRate", -1m, "Catalog.InvalidDailyRate" },
        { "dailyRate", 10_000.01m, "Catalog.InvalidDailyRate" },
        { "dailyRate", 10.123m, "Catalog.InvalidDailyRate" },
    };

    [Theory]
    [InlineData(0.01)]
    [InlineData(129)]
    [InlineData(10_000)]
    [InlineData(99.99)]
    public void Validate_ValidRequest_IsValid(decimal dailyRate)
    {
        Assert.True(_validator.Validate(new CreateCategoryRequest("Ekonomiczna", dailyRate)).IsValid);
    }

    [Fact]
    public void Validate_NameAtMaxLength_IsValid()
    {
        Assert.True(_validator.Validate(new CreateCategoryRequest(new string('a', Category.NameMaxLength), 100m)).IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public void Validate_InvalidField_ReturnsSingleErrorWithCodeForThatField(string field, object? value, string code)
    {
        var error = Assert.Single(_validator.Validate(WithField(field, value)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_SeveralInvalidFields_ReturnsOneErrorPerField()
    {
        var request = new CreateCategoryRequest("", 0m);

        var errors = _validator.Validate(request).ToErrors();

        Assert.Equal(
            [
                ("name", "Catalog.NameRequired"),
                ("dailyRate", "Catalog.InvalidDailyRate"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
    }

    private static CreateCategoryRequest WithField(string field, object? value) => field switch
    {
        "name" => Valid with { Name = (string)value! },
        "dailyRate" => Valid with { DailyRate = (decimal?)value },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown field."),
    };

    private static CreateCategoryRequest Valid => new("Ekonomiczna", 129m);
}
