using CarRental.Api.SharedKernel.Http;

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CarRental.Api.Infrastructure.OpenApi;

/// <summary>
/// Appends the error codes declared with <see cref="ErrorEndpointExtensions.ProducesErrors"/> to the description
/// of each error response, e.g. <c>Conflict. Error codes: Reservations.Overlap.</c>
/// </summary>
internal sealed class ErrorCodesOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var errorsByStatus = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<ProducesErrorsMetadata>()
            .SelectMany(metadata => metadata.Errors)
            .GroupBy(error => ErrorOrResultExtensions.ToStatusCode(error.Type));

        foreach (var errors in errorsByStatus)
        {
            if (operation.Responses?.TryGetValue(errors.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), out var response) != true
                || response is not OpenApiResponse openApiResponse)
            {
                continue;
            }

            var codes = string.Join(", ", errors.Select(error => error.Code).Distinct(StringComparer.Ordinal));
            openApiResponse.Description = $"{openApiResponse.Description?.TrimEnd('.')}. Error codes: {codes}.";
        }

        return Task.CompletedTask;
    }
}
