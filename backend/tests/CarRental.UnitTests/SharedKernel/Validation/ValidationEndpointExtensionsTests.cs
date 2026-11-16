using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.UnitTests.SharedKernel.Validation;

/// <summary>
/// Misconfigured endpoints fail when the endpoints are built (at startup), not on the first request.
/// </summary>
public class ValidationEndpointExtensionsTests
{
    [Fact]
    public async Task WithValidation_WithoutRequestParameter_FailsWhenEndpointsAreBuilt()
    {
        await using var app = CreateApp(registerValidator: true);
        app.MapPost("/", () => "ok").WithValidation<TestRequest>();

        var exception = Assert.Throws<InvalidOperationException>(() => BuildEndpoints(app));

        Assert.Contains(nameof(TestRequest), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithValidation_WithoutRegisteredValidator_FailsWhenEndpointsAreBuilt()
    {
        await using var app = CreateApp(registerValidator: false);
        app.MapPost("/", (TestRequest request) => request.Name).WithValidation<TestRequest>();

        var exception = Assert.Throws<InvalidOperationException>(() => BuildEndpoints(app));

        Assert.Contains("No validator", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithValidation_WhenConfigured_BuildsEndpoint()
    {
        await using var app = CreateApp(registerValidator: true);
        app.MapPost("/", (TestRequest request) => request.Name).WithValidation<TestRequest>();

        Assert.Single(BuildEndpoints(app));
    }

    private static WebApplication CreateApp(bool registerValidator)
    {
        var builder = WebApplication.CreateSlimBuilder();
        if (registerValidator)
        {
            builder.Services.AddScoped<IValidator<TestRequest>, TestRequestValidator>();
        }

        return builder.Build();
    }

    private static List<Endpoint> BuildEndpoints(IEndpointRouteBuilder app) =>
        app.DataSources.SelectMany(source => source.Endpoints).ToList();

    public sealed record TestRequest(string Name);

    private sealed class TestRequestValidator : AbstractValidator<TestRequest>
    {
        public TestRequestValidator()
        {
            RuleFor(request => request.Name).NotEmpty();
        }
    }
}
