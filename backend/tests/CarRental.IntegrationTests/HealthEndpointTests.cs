using System.Net;

using CarRental.IntegrationTests.Infrastructure;

namespace CarRental.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public class HealthEndpointTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task Health_ReturnsOk_InDevelopment()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
