using System.Net;
using System.Net.Http.Json;
using AMApi.Tests.Infrastructure;

namespace AMApi.Tests.Integration;

public class AuthEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsToken()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new { username = "amiao", password = "199423" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResult>();
        Assert.NotNull(body?.Token);
        Assert.Equal("amiao", body?.Username);
        Assert.Equal("Admin", body?.Role);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new { username = "amiao", password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsUserInfo()
    {
        // Login first
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login",
            new { username = "amiao", password = "199423" });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loginBody = await loginResp.Content.ReadFromJsonAsync<LoginResult>();
        Assert.NotNull(loginBody?.Token);

        // Call /me
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginBody.Token);
        var meResp = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        var meBody = await meResp.Content.ReadFromJsonAsync<MeResult>();
        Assert.Equal("amiao", meBody?.Username);
    }

    private record LoginResult(string Token, int UserId, string Username, string Role);
    private record MeResult(int Id, string Username, string Role, DateTime CreatedAt);
}
