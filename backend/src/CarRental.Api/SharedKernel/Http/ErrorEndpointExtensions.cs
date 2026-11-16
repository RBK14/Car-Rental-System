using ErrorOr;

namespace CarRental.Api.SharedKernel.Http;

/// <summary>
/// Error responses an endpoint can return, listed in OpenAPI with their error codes, so the frontend
/// knows which <c>code</c> values to translate.
/// </summary>
internal sealed record ProducesErrorsMetadata(IReadOnlyList<Error> Errors);

internal static class ErrorEndpointExtensions
{
    /// <summary>
    /// Documents the problem responses for <paramref name="errors"/> (catalogue errors the handler may return):
    /// one response per status code (400 as a validation problem), with the error codes in its description.
    /// </summary>
    /// <example><c>.ProducesErrors(Errors.Reservations.NotFound, Errors.Reservations.Overlap)</c></example>
    public static RouteHandlerBuilder ProducesErrors(this RouteHandlerBuilder builder, params Error[] errors)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(errors);

        foreach (var status in errors.Select(error => ErrorOrResultExtensions.ToStatusCode(error.Type)).Distinct())
        {
            builder = status == StatusCodes.Status400BadRequest
                ? builder.ProducesValidationProblem()
                : builder.ProducesProblem(status);
        }

        return builder.WithMetadata(new ProducesErrorsMetadata(errors));
    }
}
