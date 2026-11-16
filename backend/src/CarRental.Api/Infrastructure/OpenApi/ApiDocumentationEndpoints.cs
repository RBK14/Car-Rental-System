using Scalar.AspNetCore;

namespace CarRental.Api.Infrastructure.OpenApi;

internal static class ApiDocumentationEndpoints
{
    /// <summary>
    /// Development only: the OpenAPI document at <c>/openapi/v1.json</c> and the Scalar API reference at <c>/scalar</c>.
    /// </summary>
    /// <remarks>
    /// No authentication yet: Scalar sends requests from the same origin, so the session cookie will be sent once
    /// cookie sign-in exists; the cookie security scheme and the XSRF header are added with authorization (CRS-47).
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
