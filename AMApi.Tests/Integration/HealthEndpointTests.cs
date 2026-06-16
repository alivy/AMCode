using System.Net;
using AMApi.Tests.Infrastructure;

namespace AMApi.Tests.Integration;

public class HealthEndpointTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task GetHealth_Returns200()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetHealth_ReturnsStatusOk()
    {
        var client = factory.CreateClient();
        var json = await client.GetStringAsync("/api/health");
        Assert.Contains("\"status\"", json);
        Assert.Contains("\"ok\"", json);
    }
}
