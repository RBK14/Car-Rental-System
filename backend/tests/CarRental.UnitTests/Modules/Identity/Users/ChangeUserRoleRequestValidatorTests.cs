using CarRental.Api.Modules.Identity.Users;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Identity.Users;

public class ChangeUserRoleRequestValidatorTests
{
    private readonly ChangeUserRoleRequestValidator _validator = new();

    [Theory]
    [InlineData("Staff")]
    [InlineData("Admin")]
    public void Validate_StaffOrAdminRole_IsValid(string role)
    {
        Assert.True(_validator.Validate(new ChangeUserRoleRequest(role)).IsValid);
    }

    [Theory]
    [InlineData("", "Identity.RoleRequired")]
    [InlineData("Customer", "Identity.InvalidStaffRole")]
    [InlineData("staff", "Identity.InvalidStaffRole")]
    [InlineData("admin", "Identity.InvalidStaffRole")]
    [InlineData("X", "Identity.InvalidStaffRole")]
    public void Validate_InvalidRole_ReturnsSingleErrorWithCodeForRoleField(string role, string code)
    {
        var error = Assert.Single(_validator.Validate(new ChangeUserRoleRequest(role)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal("role", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
