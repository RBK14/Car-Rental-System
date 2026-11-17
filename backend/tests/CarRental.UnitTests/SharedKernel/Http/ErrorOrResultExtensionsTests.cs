using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CarRental.UnitTests.SharedKernel.Http;

public class ErrorOrResultExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    [InlineData(ErrorType.Unexpected, StatusCodes.Status500InternalServerError)]
    public void ToProblem_MapsErrorTypeToStatusCode(ErrorType type, int expectedStatus)
    {
        var error = Error.Custom((int)type, "Reservations.Overlap", "The car is already reserved in this period.");

        var problem = Assert.IsType<ProblemHttpResult>(new[] { error }.ToProblem());

        Assert.Equal(expectedStatus, problem.StatusCode);
        Assert.Equal(expectedStatus, problem.ProblemDetails.Status);
        Assert.Equal("The car is already reserved in this period.", problem.ProblemDetails.Detail);
        Assert.Equal("Reservations.Overlap", problem.ProblemDetails.Extensions[ErrorOrResultExtensions.CodeExtension]);
    }

    [Fact]
    public void ToProblem_ForValidationErrors_ReturnsValidationProblemGroupedByField()
    {
        Error[] errors =
        [
            Error.Validation("Reservations.EndBeforeStart", "End must be after start.", FieldMetadata("endAt")),
            Error.Validation("Reservations.EndTooFar", "End is too far in the future.", FieldMetadata("endAt")),
            Error.Validation("Reservations.CarRequired", "Car is required."),
        ];

        var problem = Assert.IsType<ValidationProblem>(errors.ToProblem());

        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.Equal(
            ["End must be after start.", "End is too far in the future."],
            problem.ProblemDetails.Errors["endAt"]);
        Assert.Equal(["Car is required."], problem.ProblemDetails.Errors["Reservations.CarRequired"]);

        var codes = Assert.IsType<Dictionary<string, string[]>>(
            problem.ProblemDetails.Extensions[ErrorOrResultExtensions.CodesExtension]);
        Assert.Equal(["Reservations.EndBeforeStart", "Reservations.EndTooFar"], codes["endAt"]);
        Assert.Equal(["Reservations.CarRequired"], codes["Reservations.CarRequired"]);
        Assert.Equal(ErrorOrResultExtensions.ValidationFailedCode, problem.ProblemDetails.Extensions[ErrorOrResultExtensions.CodeExtension]);
    }

    [Fact]
    public void ToProblem_ForMixedErrors_UsesFirstError()
    {
        Error[] errors =
        [
            Error.Validation("Reservations.EndBeforeStart", "End must be after start."),
            Error.NotFound("Fleet.CarNotFound", "Car not found."),
        ];

        var problem = Assert.IsType<ProblemHttpResult>(errors.ToProblem());

        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.Equal("Reservations.EndBeforeStart", problem.ProblemDetails.Extensions[ErrorOrResultExtensions.CodeExtension]);
    }

    [Fact]
    public void ToProblem_WithoutErrors_Throws()
    {
        Assert.Throws<ArgumentException>(() => Array.Empty<Error>().ToProblem());
    }

    [Fact]
    public void ToResult_ForValue_ReturnsSuccessResult()
    {
        ErrorOr<int> result = 42;

        var ok = Assert.IsType<Ok<int>>(result.ToResult(TypedResults.Ok));

        Assert.Equal(42, ok.Value);
    }

    [Fact]
    public void ToResult_ForError_ReturnsProblem()
    {
        ErrorOr<int> result = Error.NotFound("Reservations.NotFound", "Reservation not found.");

        var problem = Assert.IsType<ProblemHttpResult>(result.ToResult(TypedResults.Ok));

        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.Equal("Reservations.NotFound", problem.ProblemDetails.Extensions[ErrorOrResultExtensions.CodeExtension]);
    }

    [Fact]
    public void AtField_CopiesValidationErrorOntoNamedField()
    {
        var error = Error.Validation("Fleet.UnknownModel", "Model not found.").AtField("modelId");

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal("Fleet.UnknownModel", error.Code);
        Assert.Equal("Model not found.", error.Description);
        Assert.Equal("modelId", error.Metadata![ErrorOrResultExtensions.FieldMetadataKey]);
    }

    [Fact]
    public void ToProblem_ForSingleError_ReturnsProblem()
    {
        var error = Error.NotFound("Fleet.CarNotFound", "Car not found.");

        var problem = Assert.IsType<ProblemHttpResult>(error.ToProblem());

        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.Equal("Fleet.CarNotFound", problem.ProblemDetails.Extensions[ErrorOrResultExtensions.CodeExtension]);
    }

    private static Dictionary<string, object> FieldMetadata(string field) =>
        new() { [ErrorOrResultExtensions.FieldMetadataKey] = field };
}
