using System.Net.Http.Headers;
using System.Text.Json;

namespace AMApi.Services;

public class AmApiClient(IHttpClientFactory httpClientFactory, IConfiguration config)
{
    private string? _accessToken;
    private DateTime _tokenExpiry = DateTime.MinValue;

    private async Task EnsureTokenAsync()
    {
        if (_accessToken is not null && DateTime.UtcNow.AddSeconds(30) < _tokenExpiry)
            return;

        using var http = httpClientFactory.CreateClient();
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = config["DidSSO:ClientId"]!,
            ["refresh_token"] = config["DidSSO:RefreshToken"]!,
        });

        var response = await http.PostAsync(config["DidSSO:TokenEndpoint"], form);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        _accessToken = doc.RootElement.GetProperty("access_token").GetString()!;
        _tokenExpiry = DateTime.UtcNow.AddSeconds(
            doc.RootElement.GetProperty("expires_in").GetInt32());
    }

    public async Task<string> GetAsync(string path)
    {
        await EnsureTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        var response = await httpClientFactory.CreateClient("amapi").SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }
}
