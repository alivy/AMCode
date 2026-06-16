using System.Net;
using System.Text;
using AMApi.Services;
using AMApi.Tests.Helpers;
using Microsoft.Extensions.Configuration;
using Moq;

namespace AMApi.Tests.Services;

public class AmApiClientTests
{
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DidSSO:TokenEndpoint"] = "https://sso.test/token",
                ["DidSSO:ClientId"] = "test-client",
                ["DidSSO:RefreshToken"] = "test-refresh",
            })
            .Build();

    private static HttpResponseMessage TokenResponse(int expiresIn = 3600) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $$"""{"access_token":"tok-abc","expires_in":{{expiresIn}}}""",
                Encoding.UTF8, "application/json")
        };

    private static HttpResponseMessage OkResponse(string body = "{}") =>
        new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static (AmApiClient client, MockHttpMessageHandler tokenHandler, MockHttpMessageHandler apiHandler)
        BuildClient()
    {
        var tokenHandler = new MockHttpMessageHandler(_ => TokenResponse());
        var apiHandler = new MockHttpMessageHandler(_ => OkResponse());
        var mockFactory = new Mock<IHttpClientFactory>();
        mockFactory.Setup(f => f.CreateClient("")).Returns(new HttpClient(tokenHandler));
        mockFactory.Setup(f => f.CreateClient("amapi"))
            .Returns(new HttpClient(apiHandler) { BaseAddress = new Uri("https://api.test") });
        return (new AmApiClient(mockFactory.Object, BuildConfig()), tokenHandler, apiHandler);
    }

    [Fact]
    public async Task GetAsync_FetchesTokenOnFirstCall()
    {
        var (client, tokenHandler, _) = BuildClient();

        await client.GetAsync("/test");

        Assert.Single(tokenHandler.Requests);
    }

    [Fact]
    public async Task GetAsync_CachesToken_DoesNotRefetchOnSecondCall()
    {
        var (client, tokenHandler, apiHandler) = BuildClient();

        await client.GetAsync("/path1");
        await client.GetAsync("/path2");

        Assert.Single(tokenHandler.Requests);      // token 只取一次
        Assert.Equal(2, apiHandler.Requests.Count); // API 调用两次
    }

    [Fact]
    public async Task GetAsync_SetsAuthorizationBearerHeader()
    {
        var (client, _, apiHandler) = BuildClient();

        await client.GetAsync("/test");

        var auth = apiHandler.Requests.Single().Headers.Authorization;
        Assert.Equal("Bearer", auth!.Scheme);
        Assert.Equal("tok-abc", auth.Parameter);
    }
}
