using CarRental.Api.Modules.Reservations.Booking;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Booking;

public class CreateReservationRequestValidatorTests
{
    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset EndAt = StartAt.AddDays(2);

    private readonly CreateReservationRequestValidator _validator = new();

    public static TheoryData<string, object?, string> InvalidFields => new()
    {
        { "carId", null, "Reservations.CarIdRequired" },
        { "startAt", null, "Reservations.StartAtRequired" },
        { "endAt", null, "Reservations.EndAtRequired" },
        { "acceptTerms", false, "Reservations.TermsNotAccepted" },
    };

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        Assert.True(_validator.Validate(Valid).IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public void Validate_InvalidField_ReturnsSingleErrorWithCodeForThatField(string field, object? value, string code)
    {
        var error = Assert.Single(_validator.Validate(WithField(field, value)).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_EndNotAfterStart_ReturnsInvalidEndAt()
    {
        var request = Valid with { EndAt = StartAt };

        var error = Assert.Single(_validator.Validate(request).ToErrors());

        Assert.Equal("Reservations.InvalidEndAt", error.Code);
        Assert.Equal("endAt", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void Validate_SeveralInvalidFields_ReturnsOneErrorPerField()
    {
        var request = new CreateReservationRequest(null, null, null, AcceptTerms: false);

        var errors = _validator.Validate(request).ToErrors();

        Assert.Equal(
            [
                ("carId", "Reservations.CarIdRequired"),
                ("startAt", "Reservations.StartAtRequired"),
                ("endAt", "Reservations.EndAtRequired"),
                ("acceptTerms", "Reservations.TermsNotAccepted"),
            ],
            errors.Select(error => ((string)error.Metadata![ErrorOrResultExtensions.FieldMetadataKey], error.Code)));
    }

    private static CreateReservationRequest WithField(string field, object? value) => field switch
    {
        "carId" => Valid with { CarId = (long?)value },
        "startAt" => Valid with { StartAt = (DateTimeOffset?)value },
        "endAt" => Valid with { EndAt = (DateTimeOffset?)value },
        "acceptTerms" => Valid with { AcceptTerms = (bool)value! },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown field."),
    };

    private static CreateReservationRequest Valid => new(1, StartAt, EndAt, AcceptTerms: true);
}
