using System.Net.Http.Json;
using System.Text.Json.Nodes;

using CarRental.Api.Infrastructure.OpenApi;
using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;
using CarRental.IntegrationTests.Infrastructure;

using ErrorOr;

using FluentValidation;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Error responses declared with <c>.ProducesErrors(...)</c> and <c>.WithValidation&lt;T&gt;()</c> appear in the OpenAPI
/// document with their error codes, problem schemas carry <c>code</c> and <c>codes</c>, and endpoints requiring
/// authorization reference the session cookie security scheme.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class OpenApiDocumentTests(CarRentalApiFactory factory) : IDisposable
{
    private const string Path = "/test/documented/{id}";
    private const string ProtectedPath = "/test/protected";
    private const string AnonymousPath = "/test/anonymous";

    private static readonly Error NotFound = Error.NotFound("Reservations.NotFound", "Reservation not found.");
    private static readonly Error Overlap = Error.Conflict("Reservations.Overlap", "The car is already reserved.");
    private static readonly Error Concurrent = Error.Conflict("Reservations.ConcurrentModification", "Changed by someone else.");
    private static readonly Error InvalidEndAt = Error.Validation("Reservations.InvalidEndAt", "End must be after start.");

    private const string ValidatedPath = "/test/validated-documented";

    private readonly WebApplicationFactory<Program> _factory = factory.WithWebHostBuilder(builder =>
        builder.ConfigureServices(services =>
        {
            services.AddScoped<IValidator<ValidatedRequest>, ValidatedRequestValidator>();
            services.AddSingleton<IStartupFilter, DocumentedEndpointStartupFilter>();
        }));

    [Fact]
    public async Task WithValidation_DocumentsErrorCodesOfTheValidatorRules()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonNode>(new Uri("/openapi/v1.json", UriKind.Relative));

        var responses = document!["paths"]![ValidatedPath]!["post"]!["responses"]!;
        Assert.EndsWith("Error codes: Reservations.InvalidEndAt.", Description(responses, "400"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProblemSchemas_IncludeCodeAndValidationCodesPerField()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonNode>(new Uri("/openapi/v1.json", UriKind.Relative));

        var schemas = document!["components"]!["schemas"]!;
        Assert.Equal("string", schemas["ProblemDetails"]!["properties"]![ErrorOrResultExtensions.CodeExtension]!["type"]!.GetValue<string>());

        var validation = schemas["HttpValidationProblemDetails"]!["properties"]!;
        Assert.Equal("string", validation[ErrorOrResultExtensions.CodeExtension]!["type"]!.GetValue<string>());
        var codes = validation[ErrorOrResultExtensions.CodesExtension]!;
        Assert.Equal("object", codes["type"]!.GetValue<string>());
        Assert.Equal("array", codes["additionalProperties"]!["type"]!.GetValue<string>());
        Assert.Equal("string", codes["additionalProperties"]!["items"]!["type"]!.GetValue<string>());
    }

    [Fact]
    public async Task ProducesErrors_DocumentsProblemResponsesWithErrorCodes()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonNode>(new Uri("/openapi/v1.json", UriKind.Relative));

        var responses = document!["paths"]![Path]!["put"]!["responses"]!;
        Assert.EndsWith("Error codes: Reservations.NotFound.", Description(responses, "404"), StringComparison.Ordinal);
        Assert.EndsWith(
            "Error codes: Reservations.Overlap, Reservations.ConcurrentModification.",
            Description(responses, "409"),
            StringComparison.Ordinal);
        Assert.EndsWith("Error codes: Reservations.InvalidEndAt.", Description(responses, "400"), StringComparison.Ordinal);
        Assert.Contains("application/problem+json", responses["409"]!["content"]!.AsObject().Select(content => content.Key));
    }

    [Fact]
    public async Task SessionCookie_IsTheSecuritySchemeOfEndpointsRequiringAuthorization()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonNode>(new Uri("/openapi/v1.json", UriKind.Relative));

        var scheme = document!["components"]!["securitySchemes"]![CookieSecurityTransformer.SchemeId]!;
        Assert.Equal("apiKey", scheme["type"]!.GetValue<string>());
        Assert.Equal("cookie", scheme["in"]!.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(scheme["name"]!.GetValue<string>()));

        var requirement = Assert.Single(document["paths"]![ProtectedPath]!["get"]!["security"]!.AsArray());
        Assert.Equal(CookieSecurityTransformer.SchemeId, Assert.Single(requirement!.AsObject()).Key);

        Assert.Null(document["paths"]![AnonymousPath]!["get"]!["security"]);
        Assert.Null(document["paths"]![Path]!["put"]!["security"]);
    }

    [Fact]
    public async Task UserList_DocumentsCamelCaseQueryParameters()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonNode>(new Uri("/openapi/v1.json", UriKind.Relative));

        var parameters = document!["paths"]!["/api/admin/users"]!["get"]!["parameters"]!.AsArray()
            .Select(parameter => parameter!["name"]!.GetValue<string>());
        Assert.Equal(["page", "pageSize", "role", "search", "sort"], parameters.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task ScalarApiReference_IsServedInDevelopment()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(new Uri("/scalar", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    public sealed record ValidatedRequest(DateTimeOffset StartAt, DateTimeOffset EndAt, string Note);

    private sealed class ValidatedRequestValidator : AbstractValidator<ValidatedRequest>
    {
        public ValidatedRequestValidator()
        {
            RuleFor(request => request.EndAt).GreaterThan(request => request.StartAt).WithError(InvalidEndAt);

            // Without a catalogue error there is no code to document.
            RuleFor(request => request.Note).MaximumLength(10);
        }
    }

    private static string Description(JsonNode responses, string status) =>
        responses[status]?["description"]?.GetValue<string>() ?? throw new InvalidOperationException($"No {status} response.");

    private sealed class DocumentedEndpointStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.UseRouting();
            app.UseEndpoints(endpoints => endpoints
                .MapPut(Path, (long id) => TypedResults.NoContent())
                .ProducesErrors(NotFound, Overlap, Concurrent, InvalidEndAt));
            app.UseEndpoints(endpoints => endpoints
                .MapPost(ValidatedPath, (ValidatedRequest request) => TypedResults.NoContent())
                .WithValidation<ValidatedRequest>());
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapGet(ProtectedPath, () => TypedResults.Ok()).RequireAuthorization(AuthPolicy.Staff);
                endpoints.MapGet(AnonymousPath, () => TypedResults.Ok()).RequireAuthorization().AllowAnonymous();
            });
        };
    }
}
