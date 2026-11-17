using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Management;

public class ListStaffReservationsQueryValidatorTests
{
    private readonly ListStaffReservationsQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new ListStaffReservationsQuery()).IsValid);
    }

    [Fact]
    public void Validate_StatusAndSearch_IsValid()
    {
        Assert.True(_validator.Validate(new ListStaffReservationsQuery(
            Search: "Kowalski",
            Status: ReservationStatus.Confirmed)).IsValid);
    }

    [Fact]
    public void Validate_SearchTooLong_ReturnsSearchTooLong()
    {
        AssertSingleError(
            new ListStaffReservationsQuery(Search: new string('a', 101)),
            "search",
            "Reservations.SearchTooLong");
    }

    [Fact]
    public void Validate_ToNotAfterFrom_ReturnsInvalidDateRange()
    {
        var from = new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero);
        var error = Assert.Single(_validator.Validate(new ListStaffReservationsQuery(From: from, To: from)).ToErrors());

        Assert.Equal("Reservations.InvalidDateRange", error.Code);
    }

    [Fact]
    public void Validate_StatusOutsideTheEnum_ReturnsInvalidStatus()
    {
        AssertSingleError(
            new ListStaffReservationsQuery(Status: (ReservationStatus)999),
            "status",
            "Reservations.InvalidStatus");
    }

    private void AssertSingleError(ListStaffReservationsQuery query, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(query).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
