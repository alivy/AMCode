using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AMApi.Tests.Integration;

public class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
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
