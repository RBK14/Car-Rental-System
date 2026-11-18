using CarRental.Api.Modules.Reservations.Dashboard;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Dashboard;

public class GetStaffDashboardQueryValidatorTests
{
    private readonly GetStaffDashboardQueryValidator _validator = new();

    [Fact]
    public void Validate_ValidRangeAndLimit_IsValid()
    {
        var from = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.FromHours(1));
        var to = from.AddHours(24);

        Assert.True(_validator.Validate(new GetStaffDashboardQuery(from, to, Limit: 10)).IsValid);
    }

    [Fact]
    public void Validate_MissingFrom_ReturnsDateRangeRequired()
    {
        var to = new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero);
        AssertContainsCode(new GetStaffDashboardQuery(null, to), "Reservations.DateRangeRequired");
    }

    [Fact]
    public void Validate_MissingTo_ReturnsDateRangeRequired()
    {
        var from = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        AssertContainsCode(new GetStaffDashboardQuery(from, null), "Reservations.DateRangeRequired");
    }

    [Fact]
    public void Validate_ToNotAfterFrom_ReturnsInvalidDateRange()
    {
        var from = new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero);
        AssertContainsCode(new GetStaffDashboardQuery(from, from), "Reservations.InvalidDateRange");
    }

    [Fact]
    public void Validate_RangeOver48Hours_ReturnsDateRangeTooLong()
    {
        var from = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        AssertContainsCode(
            new GetStaffDashboardQuery(from, from.AddHours(48).AddTicks(1)),
            "Reservations.DateRangeTooLong");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Validate_LimitOutOfRange_ReturnsInvalidLimit(int limit)
    {
        var from = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        AssertSingleError(
            new GetStaffDashboardQuery(from, from.AddHours(24), limit),
            "limit",
            "Reservations.InvalidLimit");
    }

    private void AssertContainsCode(GetStaffDashboardQuery query, string code) =>
        Assert.Contains(_validator.Validate(query).ToErrors(), error => error.Code == code);

    private void AssertSingleError(GetStaffDashboardQuery query, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(query).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
