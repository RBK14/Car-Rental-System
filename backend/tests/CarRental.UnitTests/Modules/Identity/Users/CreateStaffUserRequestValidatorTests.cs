using CarRental.Api.Modules.Identity.Users;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;
using CarRental.UnitTests.Modules.Identity.Auth;

namespace CarRental.UnitTests.Modules.Identity.Users;

public class CreateStaffUserRequestValidatorTests
{
    private readonly CreateStaffUserRequestValidator _validator = new(ApplicationIdentityOptions.Create());

    public static TheoryData<string, string, string> InvalidFields => new()
    {
        { "email", "", "Identity.EmailRequired" },
        { "email", "jan.kowalski.example.com", "Identity.InvalidEmail" },

        { "password", "", "Identity.PasswordRequired" },
        { "password", "Abcde1!", "Identity.PasswordTooWeak" },
        { "password", "abcdef1!", "Identity.PasswordTooWeak" },
        { "password", "Abcdefg1", "Identity.PasswordTooWeak" },

        { "firstName", "", "Identity.FirstNameRequired" },
        { "lastName", "", "Identity.LastNameRequired" },

        { "phoneNumber", "12345678", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "+", "Identity.InvalidPhoneNumber" },
        { "phoneNumber", "123.456.789", "Identity.InvalidPhoneNumber" },

        { "role", "", "Identity.RoleRequired" },
        { "role", "Customer", "Identity.InvalidStaffRole" },
        { "role", "admin", "Identity.InvalidStaffRole" },
        { "role", "X", "Identity.InvalidStaffRole" },
    };

    [Theory]
    [InlineData("Staff")]
    [InlineData("Admin")]
    public void Validate_ValidRequest_IsValidForStaffAndAdminRoles(string role)
    {
        Assert.True(_validator.Validate(Valid with { Role = role }).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("+48 123-456-789")]
    public void Validate_OptionalPhoneNumber_IsValidWhenAbsentOrWellFormed(string? phoneNumber)
    {
        Assert.True(_validator.Validate(Valid with { PhoneNumber = phoneNumber }).IsValid);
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
        var request = Valid with { Email = "", Password = "short", PhoneNumber = "abc", Role = "Customer" };

        var errors = _validator.Validate(request).ToErrors();

        Assert.Equal(
            [
                ("email", "Identity.EmailRequired"),
                ("password", "Identity.PasswordTooWeak"),
                ("phoneNumber", "Identity.InvalidPhoneNumber"),
                ("role", "Identity.InvalidStaffRole"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
    }

    private static CreateStaffUserRequest Valid => new(
        Email: "jan.kowalski@example.com",
        Password: "Abcdef1!",
        FirstName: "Jan",
        LastName: "Kowalski",
        PhoneNumber: "+48 123-456-789",
        Role: "Staff");

    // A request with valid data everywhere except the given field, which is set to the given value.
    private static CreateStaffUserRequest WithField(string field, string value)
    {
        var valid = Valid;

        return field switch
        {
            "email" => valid with { Email = value },
            "password" => valid with { Password = value },
            "firstName" => valid with { FirstName = value },
            "lastName" => valid with { LastName = value },
            "phoneNumber" => valid with { PhoneNumber = value },
            "role" => valid with { Role = value },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
        };
    }
}
