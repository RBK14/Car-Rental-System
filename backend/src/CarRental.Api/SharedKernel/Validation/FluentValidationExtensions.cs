using System.Text.Json;

using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using FluentValidation;
using FluentValidation.Results;

namespace CarRental.Api.SharedKernel.Validation;

/// <summary>
/// Bridges FluentValidation and ErrorOr, so validators reuse errors from the module error catalogues
/// (e.g. <c>Errors.Reservations.InvalidEndAt</c>) and their failures map to the same codes in the API.
/// </summary>
internal static class FluentValidationExtensions
{
    /// <summary>Uses the code and description of a catalogue <paramref name="error"/> for this rule.</summary>
    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Error error)
    {
        ArgumentNullException.ThrowIfNull(rule);

        return rule.WithErrorCode(error.Code).WithMessage(error.Description);
    }

    /// <summary>
    /// Converts validation failures to <see cref="ErrorType.Validation"/> errors, each naming its request field
    /// (camelCase, as in JSON) in <see cref="ErrorOrResultExtensions.FieldMetadataKey"/>.
    /// </summary>
    public static List<Error> ToErrors(this ValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.Errors
            .Select(failure => Error.Validation(
                failure.ErrorCode,
                failure.ErrorMessage,
                new Dictionary<string, object> { [ErrorOrResultExtensions.FieldMetadataKey] = ToJsonPath(failure.PropertyName) }))
            .ToList();
    }

    // "Driver.FirstName" -> "driver.firstName", so field keys match the JSON request body.
    private static string ToJsonPath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
