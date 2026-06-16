using System.Net.Http.Headers;
using System.Text.Json;

namespace AMApi.Services;

public class AmApiClient(IHttpClientFactory httpClientFactory, IConfiguration config)
{
    private string? _accessToken;
    private DateTime _tokenExpiry = DateTime.MinValue;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private async Task EnsureTokenAsync()
    {
        if (_accessToken is not null && DateTime.UtcNow.AddSeconds(30) < _tokenExpiry)
            return;

        await _tokenLock.WaitAsync();
        try
        {
            // Double-check inside the lock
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
            _accessToken = doc.RootElement.GetProperty("access_token").GetString()
                ?? throw new InvalidOperationException("Token endpoint returned null access_token");
            _tokenExpiry = DateTime.UtcNow.AddSeconds(
                doc.RootElement.GetProperty("expires_in").GetInt32());
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    public async Task<string> GetAsync(string path)
    {
        await EnsureTokenAsync();
        var response = await SendWithTokenAsync(path);

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            // Token was revoked server-side; clear cache under lock and retry once
            await _tokenLock.WaitAsync();
            try { _accessToken = null; _tokenExpiry = DateTime.MinValue; }
            finally { _tokenLock.Release(); }
            await EnsureTokenAsync();
            response = await SendWithTokenAsync(path);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    private async Task<HttpResponseMessage> SendWithTokenAsync(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        return await httpClientFactory.CreateClient("amapi").SendAsync(request);
    }
}
