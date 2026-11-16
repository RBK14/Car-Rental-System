using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.UnitTests.SharedKernel.Paging;

public class PageQueryValidatorTests
{
    private static readonly SortMap<Item> Sort = new SortMap<Item>(item => item.Id).Add("name", item => item.Name);

    private readonly TestListQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new TestListQuery()).IsValid);
    }

    [Theory]
    [InlineData(1, 1, "name")]
    [InlineData(1000, PageQuery.MaxPageSize, "-name")]
    public void Validate_WithinLimits_IsValid(int page, int pageSize, string sort)
    {
        Assert.True(_validator.Validate(new TestListQuery(page, pageSize, sort)).IsValid);
    }

    [Fact]
    public void Validate_InvalidPagingAndFilter_ReturnsAllErrorsWithCodesPerField()
    {
        var errors = _validator.Validate(new TestListQuery(Page: 0, PageSize: 101, Sort: "id", MinRate: -1)).ToErrors();

        Assert.Equal(
            [
                ("page", "Paging.InvalidPage"),
                ("pageSize", "Paging.InvalidPageSize"),
                ("sort", "Paging.InvalidSort"),
                ("minRate", "Test.InvalidMinRate"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
        Assert.Contains("Allowed fields: name.", errors[2].Description, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(PageQuery.MaxPageSize + 1)]
    public void Validate_PageSizeOutOfRange_IsInvalid(int pageSize)
    {
        var failure = Assert.Single(_validator.Validate(new TestListQuery(PageSize: pageSize)).Errors);

        Assert.Equal(PagingErrors.InvalidPageSize.Code, failure.ErrorCode);
    }

    internal sealed record Item(long Id, string Name);

    internal sealed record TestListQuery(
        int Page = 1,
        int PageSize = PageQuery.DefaultPageSize,
        string? Sort = null,
        decimal? MinRate = null) : PageQuery(Page, PageSize, Sort);

    private sealed class TestListQueryValidator : PageQueryValidator<TestListQuery>
    {
        public TestListQueryValidator()
            : base(Sort)
        {
            RuleFor(query => query.MinRate)
                .GreaterThanOrEqualTo(0)
                .WithError(ErrorOr.Error.Validation("Test.InvalidMinRate", "Minimum rate must not be negative."));
        }
    }
}
