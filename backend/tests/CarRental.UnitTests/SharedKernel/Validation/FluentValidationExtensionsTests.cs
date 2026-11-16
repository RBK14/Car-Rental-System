using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using ErrorOr;

using FluentValidation;

namespace CarRental.UnitTests.SharedKernel.Validation;

public class FluentValidationExtensionsTests
{
    private static readonly Error InvalidEndAt =
        Error.Validation("Reservations.InvalidEndAt", "End must be after start.");

    private static readonly Error DriverNameRequired =
        Error.Validation("Reservations.DriverNameRequired", "Driver first name is required.");

    [Fact]
    public void WithError_UsesCodeAndDescriptionOfCatalogueError()
    {
        var result = new TestRequestValidator().Validate(new TestRequest(EndAfterStart: false, new TestDriver("Jan")));

        var failure = Assert.Single(result.Errors);
        Assert.Equal("Reservations.InvalidEndAt", failure.ErrorCode);
        Assert.Equal("End must be after start.", failure.ErrorMessage);
    }

    [Fact]
    public void ToErrors_ReturnsValidationErrorsWithCamelCaseField()
    {
        var result = new TestRequestValidator().Validate(new TestRequest(EndAfterStart: false, new TestDriver("")));

        var errors = result.ToErrors();

        Assert.All(errors, error => Assert.Equal(ErrorType.Validation, error.Type));
        Assert.Collection(
            errors,
            error =>
            {
                Assert.Equal(InvalidEndAt.Code, error.Code);
                Assert.Equal("endAfterStart", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
            },
            error =>
            {
                Assert.Equal(DriverNameRequired.Code, error.Code);
                Assert.Equal("driver.firstName", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
            });
    }

    [Fact]
    public void ToErrors_ForValidResult_ReturnsEmptyList()
    {
        var result = new TestRequestValidator().Validate(new TestRequest(EndAfterStart: true, new TestDriver("Jan")));

        Assert.Empty(result.ToErrors());
    }

    internal sealed record TestDriver(string FirstName);

    internal sealed record TestRequest(bool EndAfterStart, TestDriver Driver);

    private sealed class TestRequestValidator : AbstractValidator<TestRequest>
    {
        public TestRequestValidator()
        {
            RuleFor(request => request.EndAfterStart).Equal(true).WithError(InvalidEndAt);
            RuleFor(request => request.Driver.FirstName).NotEmpty().WithError(DriverNameRequired);
        }
    }
}
