using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.Modules.Reservations.Handover;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Handover;

public class ExtendReservationTermRequestValidatorTests
{
    private static readonly DateTimeOffset EndAt = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly ExtendReservationTermRequestValidator _validator = new();

    [Fact]
    public void Validate_WithoutPenalty_IsValid()
    {
        Assert.True(_validator.Validate(new ExtendReservationTermRequest(EndAt, null, null)).IsValid);
    }

    [Fact]
    public void Validate_WithPenalty_IsValid()
    {
        Assert.True(_validator.Validate(new ExtendReservationTermRequest(EndAt, 50m, "Late")).IsValid);
    }

    [Fact]
    public void Validate_MissingEndAt_ReturnsEndAtRequired()
    {
        var error = Assert.Single(_validator.Validate(new ExtendReservationTermRequest(null, null, null)).ToErrors());

        Assert.Equal("Reservations.EndAtRequired", error.Code);
        Assert.Equal("endAt", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_PenaltyWithoutReason_ReturnsPenaltyReasonRequired()
    {
        var error = Assert.Single(_validator.Validate(new ExtendReservationTermRequest(EndAt, 50m, null)).ToErrors());

        Assert.Equal("Reservations.PenaltyReasonRequired", error.Code);
        Assert.Equal("penaltyReason", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_ReasonWithoutAmount_ReturnsPenaltyAmountRequired()
    {
        var error = Assert.Single(_validator.Validate(new ExtendReservationTermRequest(EndAt, null, "Late")).ToErrors());

        Assert.Equal("Reservations.PenaltyAmountRequired", error.Code);
        Assert.Equal("penaltyAmount", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_NonPositivePenalty_ReturnsInvalidPenaltyAmount(decimal amount)
    {
        var error = Assert.Single(
            _validator.Validate(new ExtendReservationTermRequest(EndAt, amount, "Late")).ToErrors());

        Assert.Equal("Reservations.InvalidPenaltyAmount", error.Code);
        Assert.Equal("penaltyAmount", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_PenaltyAboveMax_ReturnsInvalidPenaltyAmount()
    {
        var error = Assert.Single(
            _validator.Validate(
                new ExtendReservationTermRequest(EndAt, Reservation.MaxPenaltyAmount + 1, "Late")).ToErrors());

        Assert.Equal("Reservations.InvalidPenaltyAmount", error.Code);
    }

    [Fact]
    public void Validate_PenaltyWithTooManyDecimals_ReturnsInvalidPenaltyAmount()
    {
        var error = Assert.Single(
            _validator.Validate(new ExtendReservationTermRequest(EndAt, 10.123m, "Late")).ToErrors());

        Assert.Equal("Reservations.InvalidPenaltyAmount", error.Code);
    }

    [Fact]
    public void Validate_PenaltyReasonTooLong_ReturnsPenaltyReasonTooLong()
    {
        var error = Assert.Single(
            _validator.Validate(new ExtendReservationTermRequest(EndAt, 10m, new string('a', 501))).ToErrors());

        Assert.Equal("Reservations.PenaltyReasonTooLong", error.Code);
        Assert.Equal("penaltyReason", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
