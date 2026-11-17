using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Reservations.Management;

public class UpdateReservationNotesRequestValidatorTests
{
    private readonly UpdateReservationNotesRequestValidator _validator = new();

    [Fact]
    public void Validate_NullNotes_IsValid()
    {
        Assert.True(_validator.Validate(new UpdateReservationNotesRequest(null)).IsValid);
    }

    [Fact]
    public void Validate_NotesTooLong_ReturnsNotesTooLong()
    {
        var error = Assert.Single(_validator.Validate(new UpdateReservationNotesRequest(new string('a', 1001))).ToErrors());

        Assert.Equal("Reservations.NotesTooLong", error.Code);
        Assert.Equal("notes", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
