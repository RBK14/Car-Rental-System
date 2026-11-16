using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Persistence;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Identity.Auth;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new(ApplicationIdentityOptions.Create());

    public static TheoryData<string, string, string> InvalidFields => new()
    {
        { "email", "", "Identity.EmailRequired" },
        { "email", "   ", "Identity.EmailRequired" },
        { "email", new string('a', IdentityModelConfiguration.EmailMaxLength) + "@example.com", "Identity.EmailTooLong" },
        { "email", "jan.kowalski.example.com", "Identity.InvalidEmail" },

        { "password", "", "Identity.PasswordRequired" },
        { "password", "Abcde1!", "Identity.PasswordTooWeak" },
        { "password", "abcdef1!", "Identity.PasswordTooWeak" },
        { "password", "ABCDEF1!", "Identity.PasswordTooWeak" },
        { "password", "Abcdefg!", "Identity.PasswordTooWeak" },
        { "password", "Abcdefg1", "Identity.PasswordTooWeak" },

        { "firstName", "", "Identity.FirstNameRequired" },
        { "firstName", new string('J', IdentityModelConfiguration.NameMaxLength + 1), "Identity.FirstNameTooLong" },

        { "lastName", "", "Identity.LastNameRequired" },
        { "lastName", new string('K', IdentityModelConfiguration.NameMaxLength + 1), "Identity.LastNameTooLong" },

        { "phoneNumber", "", "Identity.PhoneNumberRequired" },
        { "phoneNumber", "12345678", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "1234567890123456", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "+", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "++123456789", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "123 456 78a", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "123.456.789", "Identity.InvalidPhoneNumber" },
    };

    [Fact]
    public void Validate_ValidRequest_HasNoErrors()
    {
        Assert.True(_validator.Validate(WithField("email", "jan.kowalski@example.com")).IsValid);
    }

    [Theory]
    [InlineData("+48 123-456-789")]
    [InlineData("123456789")]
    [InlineData("123-456-789-012-345")]
    [InlineData("+123456789012345")]
    public void Validate_PhoneNumberWithinDigitLimits_IsValid(string phoneNumber)
    {
        Assert.True(_validator.Validate(WithField("phoneNumber", phoneNumber)).IsValid);
    }

    [Fact]
    public void Validate_NameAtMaxLength_IsValid()
    {
        var name = new string('J', IdentityModelConfiguration.NameMaxLength);

        Assert.True(_validator.Validate(WithField("firstName", name) with { LastName = name }).IsValid);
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
        var request = WithField("email", "") with { Password = "short", PhoneNumber = "abc" };

        var errors = _validator.Validate(request).ToErrors();

        Assert.Equal(
            [
                ("email", "Identity.EmailRequired"),
                ("password", "Identity.PasswordTooWeak"),
                ("phoneNumber", "Identity.InvalidPhoneNumber"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
    }

    // A request with valid data everywhere except the given field, which is set to the given value.
    private static RegisterRequest WithField(string field, string value)
    {
        var valid = new RegisterRequest(
            Email: "jan.kowalski@example.com",
            Password: "Abcdef1!",
            FirstName: "Jan",
            LastName: "Kowalski",
            PhoneNumber: "+48 123-456-789");

        return field switch
        {
            "email" => valid with { Email = value },
            "password" => valid with { Password = value },
            "firstName" => valid with { FirstName = value },
            "lastName" => valid with { LastName = value },
            "phoneNumber" => valid with { PhoneNumber = value },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
        };
    }
}
