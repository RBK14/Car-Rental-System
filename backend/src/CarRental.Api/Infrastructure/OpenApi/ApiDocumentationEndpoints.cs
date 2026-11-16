using Scalar.AspNetCore;

namespace CarRental.Api.Infrastructure.OpenApi;

internal static class ApiDocumentationEndpoints
{
    /// <summary>
    /// Development only: the OpenAPI document at <c>/openapi/v1.json</c> and the Scalar API reference at <c>/scalar</c>.
    /// </summary>
    /// <remarks>
    /// Scalar sends requests from the API's origin, so after signing in (<c>POST /api/auth/login</c> in Scalar)
    /// the browser attaches the session cookie to calls of protected endpoints; operations that need it show the
    /// <c>cookie</c> security scheme (<see cref="CookieSecurityTransformer"/>). The XSRF header for modifying
    /// requests is added with antiforgery (CRS-49).
    /// </remarks>
    public static WebApplication MapApiDocumentation(this WebApplication app)
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options => options
            .WithTitle("Car Rental API")
            .WithDefaultHttpClient(ScalarTarget.Http, ScalarClient.Fetch));

        return app;
    }
}
