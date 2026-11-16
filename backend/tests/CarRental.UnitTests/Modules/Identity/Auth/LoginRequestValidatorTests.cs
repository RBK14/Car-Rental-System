using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Identity.Auth;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    [Fact]
    public void Validate_PresentCredentials_IsValid()
    {
        Assert.True(_validator.Validate(new LoginRequest("jan.kowalski@example.com", "x")).IsValid);
    }

    [Fact]
    public void Validate_EmailWithoutFormatRules_IsValid()
    {
        Assert.True(_validator.Validate(new LoginRequest("not-an-email", "Abcdef1!")).IsValid);
    }

    [Theory]
    [InlineData("", "password", "email", "Identity.EmailRequired")]
    [InlineData("jan.kowalski@example.com", "", "password", "Identity.PasswordRequired")]
    public void Validate_EmptyField_ReturnsSingleErrorWithCodeForThatField(
        string email,
        string password,
        string field,
        string code)
    {
        var error = Assert.Single(_validator.Validate(new LoginRequest(email, password)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_BothFieldsEmpty_ReturnsOneErrorPerField()
    {
        var errors = _validator.Validate(new LoginRequest("", "")).ToErrors();

        Assert.Equal(
            [
                ("email", "Identity.EmailRequired"),
                ("password", "Identity.PasswordRequired"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
    }
}
