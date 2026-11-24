using CarRental.Api.Modules.Catalog.Cars;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

namespace CarRental.UnitTests.Modules.Catalog.Cars;

public class SearchCarsQueryValidatorTests
{
    private static readonly DateTimeOffset From = new(2030, 3, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly SearchCarsQueryValidator _validator = new();

    [Fact]
    public void Validate_PeriodOnly_IsValid()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Fact]
    public void Validate_OneMinutePeriod_IsValid()
    {
        Assert.True(_validator.Validate(Valid() with { To = From.AddMinutes(1) }).IsValid);
    }

    [Fact]
    public void Validate_PickupInThePast_IsValidBecauseRb02OnlyOrdersTheDates()
    {
        var query = Valid() with { From = new DateTimeOffset(2000, 1, 1, 10, 0, 0, TimeSpan.Zero) };

        Assert.True(_validator.Validate(query).IsValid);
    }

    [Fact]
    public void Validate_AllFilters_IsValid()
    {
        var query = Valid() with
        {
            CategoryId = 1,
            MakeId = 2,
            PriceMax = 0.01m,
            Transmission = Transmission.Automatic,
            Seats = 1,
            Drivetrain = Drivetrain.Awd,
            FuelType = FuelType.Electric,
        };

        Assert.True(_validator.Validate(query).IsValid);
    }

    [Theory]
    [InlineData("price")]
    [InlineData("-price")]
    [InlineData("make,model")]
    [InlineData("-seats,price")]
    public void Validate_KnownSortFields_IsValid(string sort)
    {
        Assert.True(_validator.Validate(Valid() with { Sort = sort }).IsValid);
    }

    [Fact]
    public void Validate_EqualDates_ReturnsInvalidDateRangeForTo()
    {
        AssertSingleError(Valid() with { To = From }, "to", "Catalog.InvalidDateRange");
    }

    [Fact]
    public void Validate_ReturnBeforePickup_ReturnsInvalidDateRangeForTo()
    {
        AssertSingleError(Valid() with { To = From.AddMinutes(-1) }, "to", "Catalog.InvalidDateRange");
    }

    [Fact]
    public void Validate_MissingFrom_ReturnsInvalidDateRange()
    {
        AssertSingleError(Valid() with { From = null }, "to", "Catalog.InvalidDateRange");
    }

    [Fact]
    public void Validate_MissingTo_ReturnsInvalidDateRange()
    {
        AssertSingleError(Valid() with { To = null }, "to", "Catalog.InvalidDateRange");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_PriceMaxNotPositive_ReturnsInvalidPriceMax(int priceMax)
    {
        AssertSingleError(Valid() with { PriceMax = priceMax }, "priceMax", "Catalog.InvalidPriceMax");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_SeatsNotPositive_ReturnsInvalidSeats(int seats)
    {
        AssertSingleError(Valid() with { Seats = seats }, "seats", "Catalog.InvalidSeats");
    }

    [Fact]
    public void Validate_TransmissionOutsideTheEnum_ReturnsInvalidTransmission()
    {
        AssertSingleError(Valid() with { Transmission = (Transmission)99 }, "transmission", "Catalog.InvalidTransmission");
    }

    [Fact]
    public void Validate_DrivetrainOutsideTheEnum_ReturnsInvalidDrivetrain()
    {
        AssertSingleError(Valid() with { Drivetrain = (Drivetrain)99 }, "drivetrain", "Catalog.InvalidDrivetrain");
    }

    [Fact]
    public void Validate_FuelTypeOutsideTheEnum_ReturnsInvalidFuelType()
    {
        AssertSingleError(Valid() with { FuelType = (FuelType)99 }, "fuelType", "Catalog.InvalidFuelType");
    }

    [Theory]
    [InlineData("registrationNumber")]
    [InlineData("mileage")]
    [InlineData("price,price")]
    public void Validate_UnknownSort_ReturnsInvalidSort(string sort)
    {
        AssertSingleError(Valid() with { Sort = sort }, "sort", "Paging.InvalidSort");
    }

    [Fact]
    public void Validate_SeveralInvalidFields_ReturnsAnErrorForEach()
    {
        var query = Valid() with { To = null, Seats = 0, Page = 0 };

        var codes = _validator.Validate(query).ToErrors().Select(error => error.Code).Order();

        Assert.Equal(["Catalog.InvalidDateRange", "Catalog.InvalidSeats", "Paging.InvalidPage"], codes);
    }

    private static SearchCarsQuery Valid() => new(From: From, To: From.AddDays(2));

    private void AssertSingleError(SearchCarsQuery query, string field, string code)
    {
        var error = Assert.Single(_validator.Validate(query).ToErrors());

        Assert.Equal(code, error.Code);
        Assert.Equal(field, error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }
}
