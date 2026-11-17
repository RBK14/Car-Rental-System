using CarRental.Api.Modules.Fleet.Cars;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Fleet.Cars;

public class CarListQueryValidatorTests
{
    private readonly CarListQueryValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_IsValid()
    {
        Assert.True(_validator.Validate(new CarListQuery()).IsValid);
    }

    [Theory]
    [InlineData("registrationNumber")]
    [InlineData("-mileage")]
    [InlineData("make,model")]
    [InlineData("category,-seats,registrationNumber")]
    public void Validate_KnownSortFields_IsValid(string sort)
    {
        Assert.True(_validator.Validate(new CarListQuery(Sort: sort)).IsValid);
    }

    [Fact]
    public void Validate_AllFilters_IsValid()
    {
        var query = new CarListQuery(
            Search: "wa",
            Status: CarStatus.Unavailable,
            CategoryId: 1,
            MakeId: 2,
            ModelId: 3,
            Transmission: Transmission.Automatic,
            FuelType: FuelType.Electric);

        Assert.True(_validator.Validate(query).IsValid);
    }

    [Theory]
    [InlineData("status")]
    [InlineData("color")]
    [InlineData("mileage,mileage")]
    public void Validate_InvalidSort_ReturnsInvalidSortForSortField(string sort)
    {
        AssertSingleError(new CarListQuery(Sort: sort), "sort", "Paging.InvalidSort");
    }

    [Fact]
    public void Validate_SearchTooLong_ReturnsSearchTooLong()
    {
        var search = new string('a', LikePattern.SearchMaxLength + 1);

        AssertSingleError(new CarListQuery(Search: search), "search", "Fleet.SearchTooLong");
    }

    [Fact]
    public void Validate_StatusOutsideTheEnum_ReturnsInvalidStatus()
    {
        AssertSingleError(new CarListQuery(Status: (CarStatus)99), "status", "Fleet.InvalidStatus");
    }

    [Fact]
    public void Validate_TransmissionOutsideTheEnum_ReturnsInvalidTransmission()
    {
        AssertSingleError(new CarListQuery(Transmission: (Transmission)99), "transmission", "Fleet.InvalidTransmission");
    }

    [Fact]
    public void Validate_FuelTypeOutsideTheEnum_ReturnsInvalidFuelType()
    {
        AssertSingleError(new CarListQuery(FuelType: (FuelType)99), "fuelType", "Fleet.InvalidFuelType");
    }

    private void AssertSingleError(CarListQuery query, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(query).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
