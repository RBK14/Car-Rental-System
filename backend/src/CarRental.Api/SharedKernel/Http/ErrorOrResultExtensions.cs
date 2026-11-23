using ErrorOr;

namespace CarRental.Api.SharedKernel.Http;

/// <summary>
/// Translates <see cref="ErrorOr{TValue}"/> errors into ProblemDetails (RFC 9457) responses.
/// The full error code (e.g. <c>Reservations.Overlap</c>) is returned in <c>extensions["code"]</c>.
/// </summary>
internal static class ErrorOrResultExtensions
{
    /// <summary>Key of the ProblemDetails extension carrying the error code.</summary>
    public const string CodeExtension = "code";

    /// <summary>
    /// Key of the ValidationProblemDetails extension carrying error codes per field,
    /// parallel to the messages in <c>errors</c>.
    /// </summary>
    public const string CodesExtension = "codes";

    /// <summary>
    /// <c>code</c> of every validation response; the codes of individual failures are in <see cref="CodesExtension"/>.
    /// </summary>
    public const string ValidationFailedCode = "Validation.Failed";

    /// <summary>
    /// Metadata key naming the request field a validation error refers to.
    /// Without it the error is listed under its code.
    /// </summary>
    public const string FieldMetadataKey = "field";

    /// <summary>Returns <paramref name="onValue"/> for a value, otherwise the matching problem response.</summary>
    public static IResult ToResult<TValue>(this ErrorOr<TValue> result, Func<TValue, IResult> onValue)
    {
        ArgumentNullException.ThrowIfNull(onValue);

        return result.IsError ? result.Errors.ToProblem() : onValue(result.Value);
    }

    /// <summary>
    /// Copy of a validation error that names the request field it refers to, so
    /// <see cref="ToProblem(IReadOnlyList{Error})"/> lists it under that field.
    /// </summary>
    public static Error AtField(this Error error, string field) => Error.Validation(
        error.Code,
        error.Description,
        new Dictionary<string, object> { [FieldMetadataKey] = field });

    /// <summary>Maps a single error to a problem response.</summary>
    public static IResult ToProblem(this Error error) => new List<Error> { error }.ToProblem();

    /// <summary>
    /// Maps errors to a problem response. When every error is a validation error the response is a
    /// <see cref="HttpValidationProblemDetails"/> (400) listing them per field; otherwise the first error decides the status.
    /// </summary>
    public static IResult ToProblem(this IReadOnlyList<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0)
        {
            throw new ArgumentException("At least one error is required to build a problem response.", nameof(errors));
        }

        var first = errors[0];
        var extensions = new Dictionary<string, object?> { [CodeExtension] = first.Code };

        if (errors.All(error => error.Type == ErrorType.Validation))
        {
            extensions[CodeExtension] = ValidationFailedCode;
            extensions[CodesExtension] = GroupByField(errors, error => error.Code);

            return TypedResults.ValidationProblem(GroupByField(errors, error => error.Description), extensions: extensions);
        }

        return TypedResults.Problem(
            detail: first.Description,
            statusCode: ToStatusCode(first.Type),
            extensions: extensions);
    }

    internal static int ToStatusCode(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static Dictionary<string, string[]> GroupByField(IEnumerable<Error> errors, Func<Error, string> selector) =>
        errors
            .GroupBy(FieldOf, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(selector).ToArray(),
                StringComparer.Ordinal);

    private static string FieldOf(Error error) =>
        error.Metadata?.TryGetValue(FieldMetadataKey, out var field) == true && field is string { Length: > 0 } name
            ? name
            : error.Code;
}
