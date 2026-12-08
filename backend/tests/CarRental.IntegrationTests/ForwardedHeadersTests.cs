using System.Net;
using System.Net.Http.Json;

using CarRental.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Behind Caddy, <c>X-Forwarded-Proto</c> and <c>X-Forwarded-For</c> from the local proxy restore the original scheme
/// and client address; the same headers from anyone else are ignored.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class ForwardedHeadersTests(CarRentalApiFactory factory) : IDisposable
{
    private const string RequestInfoPath = "/test/request-info";

    /// <summary>Test-only header setting the connection's remote address, which the test server leaves empty.</summary>
    private const string RemoteIpHeader = "X-Test-Remote-Ip";

    private readonly WebApplicationFactory<Program> _factory = factory.WithWebHostBuilder(builder =>
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, RequestInfoStartupFilter>()));

    [Fact]
    public async Task ForwardedHeadersFromLoopbackProxy_RestoreSchemeAndClientAddress()
    {
        var info = await GetRequestInfoAsync(remoteIp: IPAddress.Loopback);

        Assert.Equal("https", info.Scheme);
        Assert.Equal("203.0.113.7", info.RemoteIp);
    }

    [Fact]
    public async Task ForwardedHeadersFromUnknownAddress_AreIgnored()
    {
        var info = await GetRequestInfoAsync(remoteIp: IPAddress.Parse("198.51.100.20"));

        Assert.Equal("http", info.Scheme);
        Assert.Equal("198.51.100.20", info.RemoteIp);
    }

    [Fact]
    public async Task ForwardedHeadersFromConfiguredProxyNetwork_RestoreSchemeAndClientAddress()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ForwardedHeaders:KnownNetworks:0", "172.30.0.0/24"));

        var info = await GetRequestInfoAsync(remoteIp: IPAddress.Parse("172.30.0.2"), factory);

        Assert.Equal("https", info.Scheme);
        Assert.Equal("203.0.113.7", info.RemoteIp);
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private async Task<RequestInfo> GetRequestInfoAsync(IPAddress remoteIp, WebApplicationFactory<Program>? factory = null)
    {
        using var client = (factory ?? _factory).CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(RequestInfoPath, UriKind.Relative));
        request.Headers.Add(RemoteIpHeader, remoteIp.ToString());
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "203.0.113.7");

        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<RequestInfo>())!;
    }

    private sealed record RequestInfo(string Scheme, string? RemoteIp);

    /// <summary>
    /// Sets the remote address before the API pipeline (as a real connection would) and reports what the request
    /// looks like after it.
    /// </summary>
    private sealed class RequestInfoStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers[RemoteIpHeader].ToString());
                return nextMiddleware(context);
            });
            next(app);
            app.Map(RequestInfoPath, branch => branch.Run(context => context.Response.WriteAsJsonAsync(
                new RequestInfo(context.Request.Scheme, context.Connection.RemoteIpAddress?.ToString()))));
        };
    }
}
