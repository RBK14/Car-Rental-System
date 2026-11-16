using System.Net;
using System.Net.Http.Json;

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
/// <c>.WithValidation&lt;T&gt;()</c> rejects invalid requests with a validation problem before the handler runs.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class RequestValidationTests(CarRentalApiFactory factory) : IDisposable
{
    private const string Path = "/test/validated";

    private static readonly Error InvalidEndAt = Error.Validation("Reservations.InvalidEndAt", "End must be after start.");
    private static readonly Error DriverNameRequired = Error.Validation("Reservations.DriverNameRequired", "Driver first name is required.");

    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly WebApplicationFactory<Program> _factory = factory.WithWebHostBuilder(builder =>
        builder.ConfigureServices(services =>
        {
            services.AddScoped<IValidator<TestRequest>, TestRequestValidator>();
            services.AddSingleton<IStartupFilter, ValidatedEndpointStartupFilter>();
        }));

    [Fact]
    public async Task ValidRequest_ReachesHandler()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            Path, new TestRequest(StartAt, StartAt.AddDays(1), new TestDriver("Jan")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("handled", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task InvalidRequest_Returns400WithCodesPerFieldAndSkipsHandler()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            Path, new TestRequest(StartAt, StartAt, new TestDriver("")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemWithCodes>();
        Assert.NotNull(problem);
        Assert.Equal(ErrorOrResultExtensions.ValidationFailedCode, problem.Code);
        Assert.Equal([InvalidEndAt.Description], problem.Errors["endAt"]);
        Assert.Equal([InvalidEndAt.Code], problem.Codes["endAt"]);
        Assert.Equal([DriverNameRequired.Code], problem.Codes["driver.firstName"]);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    public sealed record TestDriver(string FirstName);

    public sealed record TestRequest(DateTimeOffset StartAt, DateTimeOffset EndAt, TestDriver Driver);

    private sealed record ValidationProblemWithCodes(
        string Code,
        Dictionary<string, string[]> Errors,
        Dictionary<string, string[]> Codes);

    private sealed class TestRequestValidator : AbstractValidator<TestRequest>
    {
        public TestRequestValidator()
        {
            RuleFor(request => request.EndAt).GreaterThan(request => request.StartAt).WithError(InvalidEndAt);
            RuleFor(request => request.Driver.FirstName).NotEmpty().WithError(DriverNameRequired);
        }
    }

    /// <summary>
    /// Appends a validated endpoint after the API pipeline, so it runs inside its error handling middleware.
    /// </summary>
    private sealed class ValidatedEndpointStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.UseRouting();
            app.UseEndpoints(endpoints => endpoints
                .MapPost(Path, (TestRequest request) => request.Driver.FirstName.Length > 0 ? "handled" : "unreachable")
                .WithValidation<TestRequest>());
        };
    }
}
