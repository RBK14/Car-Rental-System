using CarRental.Api.SharedKernel.Http;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CarRental.Api.Infrastructure.OpenApi;

/// <summary>
/// Adds the extensions written by <see cref="ErrorOrResultExtensions"/> to the problem schemas, so clients generated
/// from <c>openapi.json</c> (Orval) get typed <c>code</c> and, for validation problems, <c>codes</c> per field.
/// </summary>
/// <remarks>
/// Both are optional: problems written by <c>UseStatusCodePages</c> (401/403 from authorization, 404) have no code.
/// </remarks>
internal sealed class ErrorCodeSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);

        var type = context.JsonTypeInfo.Type;
        if (!typeof(ProblemDetails).IsAssignableFrom(type))
        {
            return Task.CompletedTask;
        }

        schema.Properties ??= new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        schema.Properties[ErrorOrResultExtensions.CodeExtension] = new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Description = "Error code to translate, e.g. Identity.EmailTaken; Validation.Failed for validation problems.",
        };

        if (typeof(HttpValidationProblemDetails).IsAssignableFrom(type))
        {
            schema.Properties[ErrorOrResultExtensions.CodesExtension] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Description = "Error codes per request field (camelCase), parallel to the messages in errors.",
                AdditionalProperties = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchema { Type = JsonSchemaType.String },
                },
            };
        }

        return Task.CompletedTask;
    }
}
