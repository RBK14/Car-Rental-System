using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Persistence;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Identity.Auth;

public class UpdateProfileRequestValidatorTests
{
    private readonly UpdateProfileRequestValidator _validator = new();

    public static TheoryData<string, string, string> InvalidFields => new()
    {
        { "firstName", "", "Identity.FirstNameRequired" },
        { "firstName", "   ", "Identity.FirstNameRequired" },
        { "firstName", new string('J', IdentityModelConfiguration.NameMaxLength + 1), "Identity.FirstNameTooLong" },

        { "lastName", "", "Identity.LastNameRequired" },
        { "lastName", new string('K', IdentityModelConfiguration.NameMaxLength + 1), "Identity.LastNameTooLong" },

        { "phoneNumber", "", "Identity.PhoneNumberRequired" },
        { "phoneNumber", "12345678", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "1234567890123456", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "123 456 78a", "Identity.InvalidPhoneNumber" },
    };

    [Fact]
    public void Validate_ValidRequest_HasNoErrors()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Fact]
    public void Validate_NameAtMaxLength_IsValid()
    {
        var name = new string('J', IdentityModelConfiguration.NameMaxLength);

        Assert.True(_validator.Validate(Valid() with { FirstName = name, LastName = name }).IsValid);
    }

    [Theory]
    [InlineData("+48 123-456-789")]
    [InlineData("123456789")]
    public void Validate_PhoneNumberFormatsOfRegistration_AreValid(string phoneNumber)
    {
        Assert.True(_validator.Validate(Valid() with { PhoneNumber = phoneNumber }).IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public void Validate_InvalidField_ReturnsSingleErrorWithCodeForThatField(string field, string value, string code)
    {
        var error = Assert.Single(_validator.Validate(WithField(field, value)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_SeveralInvalidFields_ReturnsOneErrorPerField()
    {
        var request = new UpdateProfileRequest(string.Empty, string.Empty, "abc");

        var codes = _validator.Validate(request).ToErrors().Select(error => error.Code);

        Assert.Equal(["Identity.FirstNameRequired", "Identity.LastNameRequired", "Identity.InvalidPhoneNumber"], codes);
    }

    private static UpdateProfileRequest Valid() => new("Jan", "Kowalski", "+48 600 100 200");

    private static UpdateProfileRequest WithField(string field, string value) => field switch
    {
        "firstName" => Valid() with { FirstName = value },
        "lastName" => Valid() with { LastName = value },
        "phoneNumber" => Valid() with { PhoneNumber = value },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown field."),
    };
}
