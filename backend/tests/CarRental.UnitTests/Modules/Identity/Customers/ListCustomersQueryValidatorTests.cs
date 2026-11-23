using CarRental.Api.Modules.Identity.Customers;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Identity.Customers;

public class ListCustomersQueryValidatorTests
{
    private readonly ListCustomersQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new ListCustomersQuery()).IsValid);
    }

    [Theory]
    [InlineData("lastName")]
    [InlineData("-email")]
    [InlineData("firstName,email")]
    public void Validate_KnownSortFields_IsValid(string sort)
    {
        Assert.True(_validator.Validate(new ListCustomersQuery(Sort: sort)).IsValid);
    }

    [Theory]
    [InlineData("role")]
    [InlineData("lastName,lastName")]
    public void Validate_UnknownOrRepeatedSortField_ReturnsInvalidSortForSortField(string sort)
    {
        var error = Assert.Single(_validator.Validate(new ListCustomersQuery(Sort: sort)).ToErrors());

        Assert.Equal("Paging.InvalidSort", error.Code);
        Assert.Equal("sort", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_SearchAtMaxLength_IsValid()
    {
        var search = new string('a', LikePattern.SearchMaxLength);

        Assert.True(_validator.Validate(new ListCustomersQuery(Search: search)).IsValid);
    }

    [Fact]
    public void Validate_SearchTooLong_ReturnsSearchTooLongForSearchField()
    {
        var search = new string('a', LikePattern.SearchMaxLength + 1);

        var error = Assert.Single(_validator.Validate(new ListCustomersQuery(Search: search)).ToErrors());

        Assert.Equal("Identity.SearchTooLong", error.Code);
        Assert.Equal("search", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_PageOutOfRangeAndSearchTooLong_ReturnsOneErrorPerField()
    {
        var query = new ListCustomersQuery(Page: 0, PageSize: 0, Search: new string('a', LikePattern.SearchMaxLength + 1));

        var errors = _validator.Validate(query).ToErrors();

        Assert.Equal(
            [
                ("page", "Paging.InvalidPage"),
                ("pageSize", "Paging.InvalidPageSize"),
                ("search", "Identity.SearchTooLong"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
    }
}
