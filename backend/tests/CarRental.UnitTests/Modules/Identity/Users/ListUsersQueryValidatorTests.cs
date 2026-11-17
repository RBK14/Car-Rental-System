using CarRental.Api.Modules.Identity.Users;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Identity.Users;

public class ListUsersQueryValidatorTests
{
    private readonly ListUsersQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new ListUsersQuery()).IsValid);
    }

    [Theory]
    [InlineData("lastName")]
    [InlineData("-email")]
    [InlineData("firstName,email")]
    [InlineData("-lastName,firstName")]
    public void Validate_KnownSortFields_IsValid(string sort)
    {
        Assert.True(_validator.Validate(new ListUsersQuery(Sort: sort)).IsValid);
    }

    [Fact]
    public void Validate_UnknownSortField_ReturnsInvalidSortForSortField()
    {
        var error = Assert.Single(_validator.Validate(new ListUsersQuery(Sort: "role")).ToErrors());

        Assert.Equal("Paging.InvalidSort", error.Code);
        Assert.Equal("sort", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_SearchAtMaxLength_IsValid()
    {
        var search = new string('a', LikePattern.SearchMaxLength);

        Assert.True(_validator.Validate(new ListUsersQuery(Search: search)).IsValid);
    }

    [Fact]
    public void Validate_SearchTooLong_ReturnsSearchTooLongForSearchField()
    {
        var search = new string('a', LikePattern.SearchMaxLength + 1);

        var error = Assert.Single(_validator.Validate(new ListUsersQuery(Search: search)).ToErrors());

        Assert.Equal("Identity.SearchTooLong", error.Code);
        Assert.Equal("search", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Customer")]
    [InlineData("Staff")]
    [InlineData("Admin")]
    public void Validate_AbsentOrKnownRole_IsValid(string? role)
    {
        Assert.True(_validator.Validate(new ListUsersQuery(Role: role)).IsValid);
    }

    [Theory]
    [InlineData("staff")]
    [InlineData("ADMIN")]
    [InlineData("Customer ")]
    [InlineData("Manager")]
    public void Validate_UnknownOrDifferentlyCasedRole_ReturnsInvalidRoleForRoleField(string role)
    {
        var error = Assert.Single(_validator.Validate(new ListUsersQuery(Role: role)).ToErrors());

        Assert.Equal("Identity.InvalidRole", error.Code);
        Assert.Equal("role", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_SeveralInvalidFields_ReturnsOneErrorPerField()
    {
        var query = new ListUsersQuery(Page: 0, Sort: "role", Search: new string('a', LikePattern.SearchMaxLength + 1), Role: "x");

        var errors = _validator.Validate(query).ToErrors();

        Assert.Equal(
            [
                ("page", "Paging.InvalidPage"),
                ("sort", "Paging.InvalidSort"),
                ("search", "Identity.SearchTooLong"),
                ("role", "Identity.InvalidRole"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
    }
}
