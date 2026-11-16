using System.Net;
using System.Net.Http.Json;

using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Every error response is a ProblemDetails: unhandled exceptions and status codes returned without a body.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ErrorResponseTests(CarRentalApiFactory factory) : IDisposable
{
    private const string ThrowPath = "/test/throw";
    private const string BadRequestPath = "/test/bad-request";
    private const string StatusPath = "/test/status";
    private const string SecretMessage = "Sensitive connection details";

    private readonly WebApplicationFactory<Program> _factory = factory.WithWebHostBuilder(builder =>
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, TestEndpointsStartupFilter>()));

    [Fact]
    public async Task UnhandledException_Returns500ProblemDetailsWithTraceIdAndNoDetails()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(new Uri(ThrowPath, UriKind.Relative));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(SecretMessage, body, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(InvalidOperationException), body, StringComparison.Ordinal);

        var problem = await ReadProblemAsync(response, StatusCodes.Status500InternalServerError);
        Assert.Null(problem.Detail);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task BadHttpRequestException_ReturnsItsStatusCode()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(new Uri(BadRequestPath, UriKind.Relative));

        var problem = await ReadProblemAsync(response, StatusCodes.Status400BadRequest);
        Assert.Null(problem.Detail);
    }

    [Theory]
    [InlineData(StatusCodes.Status401Unauthorized)]
    [InlineData(StatusCodes.Status403Forbidden)]
    [InlineData(StatusCodes.Status409Conflict)]
    public async Task StatusCodeWithoutBody_ReturnsProblemDetails(int status)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(new Uri($"{StatusPath}/{status}", UriKind.Relative));

        var problem = await ReadProblemAsync(response, status);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task UnknownRoute_Returns404ProblemDetails()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/does-not-exist", UriKind.Relative));

        await ReadProblemAsync(response, StatusCodes.Status404NotFound);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static async Task<ProblemDetails> ReadProblemAsync(HttpResponseMessage response, int expectedStatus)
    {
        Assert.Equal(expectedStatus, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(expectedStatus, problem.Status);

        return problem;
    }

    /// <summary>
    /// Appends test endpoints after the API pipeline, so they run inside its error handling middleware.
    /// </summary>
    private sealed class TestEndpointsStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map(ThrowPath, branch => branch.Run(_ => throw new InvalidOperationException(SecretMessage)));
            app.Map(BadRequestPath, branch => branch.Run(_ => throw new BadHttpRequestException(SecretMessage)));
            app.Map(StatusPath, branch => branch.Run(context =>
            {
                context.Response.StatusCode = int.Parse(context.Request.Path.Value!.Trim('/'), System.Globalization.CultureInfo.InvariantCulture);
                return Task.CompletedTask;
            }));
        };
    }
}
