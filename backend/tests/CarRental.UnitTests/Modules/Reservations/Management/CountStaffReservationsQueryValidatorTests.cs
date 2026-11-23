using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Management;

public class CountStaffReservationsQueryValidatorTests
{
    private readonly CountStaffReservationsQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new CountStaffReservationsQuery()).IsValid);
    }

    [Fact]
    public void Validate_SearchTooLong_ReturnsSearchTooLong()
    {
        var error = Assert.Single(
            _validator.Validate(new CountStaffReservationsQuery(Search: new string('a', 101))).ToErrors());

        Assert.Equal("Reservations.SearchTooLong", error.Code);
        Assert.Equal("search", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_ToNotAfterFrom_ReturnsInvalidDateRange()
    {
        var from = new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero);
        var error = Assert.Single(
            _validator.Validate(new CountStaffReservationsQuery(From: from, To: from)).ToErrors());

        Assert.Equal("Reservations.InvalidDateRange", error.Code);
    }
}
