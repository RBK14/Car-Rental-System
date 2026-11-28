using CarRental.Api.Modules.Reservations.Booking;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Booking;

public class ListMyReservationsQueryValidatorTests
{
    private readonly ListMyReservationsQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new ListMyReservationsQuery()).IsValid);
    }

    [Theory]
    [InlineData("startAt")]
    [InlineData("-endAt")]
    [InlineData("number,createdAt")]
    [InlineData("-totalPrice,startAt")]
    public void Validate_KnownSortFields_IsValid(string sort)
    {
        Assert.True(_validator.Validate(new ListMyReservationsQuery(Sort: sort)).IsValid);
    }

    [Fact]
    public void Validate_StatusFilter_IsValid()
    {
        Assert.True(_validator.Validate(new ListMyReservationsQuery(Status: ReservationStatus.Confirmed)).IsValid);
    }

    [Theory]
    [InlineData("status")]
    [InlineData("unknown")]
    [InlineData("startAt,startAt")]
    public void Validate_InvalidSort_ReturnsInvalidSortForSortField(string sort)
    {
        AssertSingleError(new ListMyReservationsQuery(Sort: sort), "sort", "Paging.InvalidSort");
    }

    [Fact]
    public void Validate_StatusOutsideTheEnum_ReturnsInvalidStatus()
    {
        AssertSingleError(new ListMyReservationsQuery(Status: (ReservationStatus)999), "status", "Reservations.InvalidStatus");
    }

    [Theory]
    [InlineData(nameof(ReservationGroup.Active))]
    [InlineData(nameof(ReservationGroup.History))]
    [InlineData(nameof(ReservationGroup.Cancelled))]
    public void Validate_GroupFilter_IsValid(string group)
    {
        var query = new ListMyReservationsQuery(Group: Enum.Parse<ReservationGroup>(group));

        Assert.True(_validator.Validate(query).IsValid);
    }

    [Fact]
    public void Validate_GroupOutsideTheEnum_ReturnsInvalidGroup()
    {
        AssertSingleError(new ListMyReservationsQuery(Group: (ReservationGroup)999), "group", "Reservations.InvalidGroup");
    }

    private void AssertSingleError(ListMyReservationsQuery query, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(query).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
