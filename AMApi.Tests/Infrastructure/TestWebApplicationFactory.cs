using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace AMApi.Tests.Infrastructure;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"amapi-test-{Guid.NewGuid()}.db");

    internal const string TestJwtKey = "test-jwt-key-for-testing-purposes-only!!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(cfg =>
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DidSSO:ApiBaseUrl"] = "https://localhost",
                ["DidSSO:ClientId"] = "test-client",
                ["DidSSO:RefreshToken"] = "test-token",
                ["Database:Path"] = _dbPath,
                ["Jwt:Key"] = TestJwtKey,
                ["Jwt:Issuer"] = "AMApi",
                ["Jwt:Audience"] = "AMApi",
                ["Jwt:ExpiryHours"] = "1",
            }));

        // Override JWT validation parameters directly so the middleware uses the test key
        // regardless of when builder.Configuration was read during startup.
        builder.ConfigureServices(services =>
        {
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, opts =>
            {
                opts.TokenValidationParameters.IssuerSigningKey =
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtKey));
                opts.TokenValidationParameters.ValidIssuer = "AMApi";
                opts.TokenValidationParameters.ValidAudience = "AMApi";
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_dbPath))
            File.Delete(_dbPath);
    }
}
