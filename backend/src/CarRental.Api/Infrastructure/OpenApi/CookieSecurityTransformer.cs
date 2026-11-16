using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace CarRental.Api.Infrastructure.OpenApi;

/// <summary>
/// Describes the Identity session cookie as the API's security scheme and marks the operations that require it
/// (endpoints with <c>RequireAuthorization</c> and without <c>AllowAnonymous</c>).
/// </summary>
/// <remarks>
/// The cookie is <c>HttpOnly</c>, so it cannot be typed in: Scalar runs on the API's origin and the browser sends
/// the cookie set by <c>POST /api/auth/login</c> with every request.
/// </remarks>
internal sealed class CookieSecurityTransformer(IOptionsMonitor<CookieAuthenticationOptions> cookieOptions)
    : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    public const string SchemeId = "cookie";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal);
        document.Components.SecuritySchemes[SchemeId] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = cookieOptions.Get(IdentityConstants.ApplicationScheme).Cookie.Name,
            Description = "Session cookie set by signing in. Sent by the browser automatically.",
        };

        return Task.CompletedTask;
    }

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (!RequiresAuthorization(context.Description.ActionDescriptor.EndpointMetadata))
        {
            return Task.CompletedTask;
        }

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeId, context.Document)] = [],
        });

        return Task.CompletedTask;
    }

    /// <summary>
    /// Mirrors the authorization middleware: <c>AllowAnonymous</c> anywhere on the endpoint wins over <c>Authorize</c>.
    /// </summary>
    private static bool RequiresAuthorization(IList<object> metadata) =>
        metadata.Any(item => item is IAuthorizeData or AuthorizationPolicy)
        && !metadata.OfType<IAllowAnonymous>().Any();
}
