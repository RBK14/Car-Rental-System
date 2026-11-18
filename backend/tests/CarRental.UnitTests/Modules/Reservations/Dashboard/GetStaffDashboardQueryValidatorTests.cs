using CarRental.Api.Modules.Reservations.Dashboard;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Dashboard;

public class GetStaffDashboardQueryValidatorTests
{
    private readonly GetStaffDashboardQueryValidator _validator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(50)]
    public void Validate_LimitInRange_IsValid(int limit) =>
        Assert.True(_validator.Validate(new GetStaffDashboardQuery(limit)).IsValid);

    [Fact]
    public void Validate_DefaultQuery_IsValid() =>
        Assert.True(_validator.Validate(new GetStaffDashboardQuery()).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Validate_LimitOutOfRange_ReturnsInvalidLimit(int limit)
    {
        var error = Assert.Single(_validator.Validate(new GetStaffDashboardQuery(limit)).ToErrors());

        Assert.Equal("Reservations.InvalidLimit", error.Code);
        Assert.Equal("limit", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
