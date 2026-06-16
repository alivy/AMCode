# AMApi 站点框架 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 从零搭建 AMApi ASP.NET Core 站点框架，包含 Controller、SQLite 数据库、AM API 客户端（含 DidSSO token 管理）、前端静态页面骨架，为后续按模块扩展功能做好准备。

**Architecture:** Controller-based ASP.NET Core API；静态文件（HTML/CSS/JS）托管于 wwwroot；SQLite via EF Core 存于 `AMApi/DB/amapi.db`；`AmApiClient`（Singleton）封装对上游 `a-webapi.didaadmin.com` 的调用，内部使用 `IHttpClientFactory` 并自动处理 DidSSO refresh_token → access_token 流程；`AppDbContext` 初始无实体，后续按功能模块添加迁移。

**Tech Stack:** .NET 8/9, ASP.NET Core, EF Core + Microsoft.EntityFrameworkCore.Sqlite, Swashbuckle (Swagger), xUnit, Moq, Microsoft.AspNetCore.Mvc.Testing

---

## File Map

| 路径 | 操作 | 用途 |
|------|------|------|
| `AMApi.sln` | 新建 | Solution 文件 |
| `.gitignore` | 新建 | 忽略 bin/obj/DB/*.db 等 |
| `AMApi/AMApi.csproj` | 新建 | 主项目，含所有依赖 |
| `AMApi/Program.cs` | 新建 | App bootstrap：服务注册、中间件、启动迁移 |
| `AMApi/appsettings.json` | 新建 | 配置：DidSSO、Database 路径 |
| `AMApi/appsettings.Development.json` | 新建 | 开发环境日志级别覆盖 |
| `AMApi/Data/AppDbContext.cs` | 新建 | EF Core DbContext（初始无实体） |
| `AMApi/DB/.gitkeep` | 新建 | 确保 DB/ 目录被 git 追踪 |
| `AMApi/Services/AmApiClient.cs` | 新建 | 上游 AM API 客户端，含 token 缓存 |
| `AMApi/Controllers/HealthController.cs` | 新建 | GET /api/health |
| `AMApi/wwwroot/index.html` | 新建 | 主导航页（功能卡片入口） |
| `AMApi/wwwroot/css/common.css` | 新建 | 共用样式 |
| `AMApi/wwwroot/js/common.js` | 新建 | 共用工具函数（fetch 封装、格式化等） |
| `AMApi/wwwroot/pages/.gitkeep` | 新建 | 功能页面目录占位符 |
| `AMApi.Tests/AMApi.Tests.csproj` | 新建 | 测试项目 |
| `AMApi.Tests/Helpers/MockHttpMessageHandler.cs` | 新建 | HTTP mock handler，记录请求 |
| `AMApi.Tests/Services/AmApiClientTests.cs` | 新建 | token 缓存单元测试 |
| `AMApi.Tests/Integration/HealthEndpointTests.cs` | 新建 | /api/health 集成测试 |

---

### Task 1: Solution 和项目文件

**Files:**
- Create: `AMApi.sln`
- Create: `AMApi/AMApi.csproj`
- Create: `.gitignore`

- [ ] **Step 1: 检查 .NET 版本**

```bash
dotnet --version
```

期望：`8.x.x` 或 `9.x.x`。`dotnet new web` 会自动使用已安装的版本，无需手动指定 TargetFramework。

- [ ] **Step 2: 初始化 git 和 Solution**

```bash
cd /home/jarvan.yan/AMCode
git init
dotnet new sln -n AMApi
```

- [ ] **Step 3: 创建 Web 项目并加入 Solution**

```bash
dotnet new web -n AMApi -o AMApi --no-restore
dotnet sln add AMApi/AMApi.csproj
```

`dotnet new web` 生成极简 ASP.NET Core 项目（minimal API 模板）。Program.cs 会在 Task 2 完全覆写。

- [ ] **Step 4: 添加 NuGet 包**

```bash
dotnet add AMApi/AMApi.csproj package Microsoft.EntityFrameworkCore.Sqlite
dotnet add AMApi/AMApi.csproj package Microsoft.EntityFrameworkCore.Design
dotnet add AMApi/AMApi.csproj package Swashbuckle.AspNetCore
dotnet restore AMApi/AMApi.csproj
```

- [ ] **Step 5: 写 .gitignore**

写入 `/home/jarvan.yan/AMCode/.gitignore`：

```
bin/
obj/
*.user
.vs/
.idea/
AMApi/DB/*.db
AMApi/DB/*.db-shm
AMApi/DB/*.db-wal
publish/
```

- [ ] **Step 6: 验证构建**

```bash
dotnet build AMApi/AMApi.csproj
```

期望：`Build succeeded. 0 Error(s)`（此时 Program.cs 还是默认模板内容）。

- [ ] **Step 7: Commit**

```bash
git add AMApi.sln AMApi/AMApi.csproj .gitignore docs/
git commit -m "chore: initialize solution, project scaffold, and gitignore"
```

---

### Task 2: appsettings + Program.cs

**Files:**
- Create: `AMApi/appsettings.json`
- Create: `AMApi/appsettings.Development.json`
- Modify: `AMApi/Program.cs`

注意：此 Task 覆写 Program.cs 后，构建会因 `AppDbContext`（Task 3）和 `AmApiClient`（Task 4）缺失而报错——这是预期的，Task 3/4 会修复。

- [ ] **Step 1: 写 appsettings.json**

写入 `AMApi/appsettings.json`：

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "DidSSO": {
    "TokenEndpoint": "https://sso-v2.didaadmin.com/connect/token",
    "ClientId": "Analysis.API",
    "ApiBaseUrl": "https://a-webapi.didaadmin.com",
    "RefreshToken": ""
  },
  "Database": {
    "Path": "DB/amapi.db"
  }
}
```

- [ ] **Step 2: 写 appsettings.Development.json**

写入 `AMApi/appsettings.Development.json`：

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information"
    }
  }
}
```

- [ ] **Step 3: 覆写 Program.cs**

写入 `AMApi/Program.cs`：

```csharp
using AMApi.Data;
using AMApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient("amapi", c =>
    c.BaseAddress = new Uri(builder.Configuration["DidSSO:ApiBaseUrl"]!));

builder.Services.AddSingleton<AmApiClient>();

var dbPath = builder.Configuration["Database:Path"] ?? "DB/amapi.db";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();

app.Run();

public partial class Program { }
```

`public partial class Program {}` 让集成测试中的 `WebApplicationFactory<Program>` 能访问 Program 类型。

- [ ] **Step 4: 确认构建报缺失类的错误（预期）**

```bash
dotnet build AMApi/AMApi.csproj 2>&1 | grep "error CS"
```

期望：报 `AppDbContext` 和 `AmApiClient` 找不到的错误。Task 3/4 会修复。

---

### Task 3: AppDbContext + SQLite + 初始迁移

**Files:**
- Create: `AMApi/Data/AppDbContext.cs`
- Create: `AMApi/DB/.gitkeep`

- [ ] **Step 1: 创建 DB 目录**

```bash
mkdir -p /home/jarvan.yan/AMCode/AMApi/DB
touch /home/jarvan.yan/AMCode/AMApi/DB/.gitkeep
```

- [ ] **Step 2: 写 AppDbContext.cs**

写入 `AMApi/Data/AppDbContext.cs`：

```csharp
using Microsoft.EntityFrameworkCore;

namespace AMApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
```

初始无实体。后续每次新增功能模块，运行 `dotnet ef migrations add <名称>` 添加迁移。

- [ ] **Step 3: 验证仅剩 AmApiClient 相关错误**

```bash
dotnet build AMApi/AMApi.csproj 2>&1 | grep "error CS"
```

期望：只剩 `AmApiClient` 找不到的错误。

---

### Task 4: AmApiClient（TDD）

**Files:**
- Create: `AMApi/Services/AmApiClient.cs`
- Create: `AMApi.Tests/AMApi.Tests.csproj`
- Create: `AMApi.Tests/Helpers/MockHttpMessageHandler.cs`
- Create: `AMApi.Tests/Services/AmApiClientTests.cs`

- [ ] **Step 1: 创建测试项目**

```bash
dotnet new xunit -n AMApi.Tests -o AMApi.Tests --no-restore
dotnet sln add AMApi.Tests/AMApi.Tests.csproj
dotnet add AMApi.Tests/AMApi.Tests.csproj package Moq
dotnet add AMApi.Tests/AMApi.Tests.csproj reference AMApi/AMApi.csproj
dotnet restore
```

- [ ] **Step 2: 写 MockHttpMessageHandler**

写入 `AMApi.Tests/Helpers/MockHttpMessageHandler.cs`：

```csharp
namespace AMApi.Tests.Helpers;

public class MockHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
    : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(handler(request));
    }
}
```

- [ ] **Step 3: 写 AmApiClientTests（先写测试，AmApiClient 尚未实现）**

写入 `AMApi.Tests/Services/AmApiClientTests.cs`：

```csharp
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
```

- [ ] **Step 4: 运行测试，确认编译失败（AmApiClient 不存在）**

```bash
dotnet test AMApi.Tests/AMApi.Tests.csproj --filter "ClassName~AmApiClientTests" 2>&1 | tail -5
```

期望：编译错误 `The type or namespace name 'AmApiClient' could not be found`。

- [ ] **Step 5: 实现 AmApiClient**

写入 `AMApi/Services/AmApiClient.cs`：

```csharp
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
```

- [ ] **Step 6: 运行测试，确认通过**

```bash
dotnet test AMApi.Tests/AMApi.Tests.csproj --filter "ClassName~AmApiClientTests" -v normal 2>&1 | tail -10
```

期望：`3 passed, 0 failed`。

- [ ] **Step 7: 验证主项目编译成功**

```bash
dotnet build AMApi/AMApi.csproj
```

期望：`Build succeeded. 0 Error(s)`。

- [ ] **Step 8: 安装 dotnet-ef 工具（如未安装）**

```bash
dotnet tool list --global | grep dotnet-ef
```

若未找到，运行：

```bash
dotnet tool install --global dotnet-ef
```

若已安装，运行更新（可选）：

```bash
dotnet tool update --global dotnet-ef
```

- [ ] **Step 9: 创建初始 EF Core 迁移**

```bash
dotnet ef migrations add Initial --project AMApi/AMApi.csproj
```

期望：在 `AMApi/Migrations/` 下生成 `<timestamp>_Initial.cs`（内容为空迁移，因为 AppDbContext 暂无实体）。

数据库文件由 `Program.cs` 启动时 `db.Database.Migrate()` 自动创建，无需手动运行 `dotnet ef database update`。

- [ ] **Step 10: Commit**

```bash
git add AMApi/Services/ AMApi/Data/ AMApi/DB/ AMApi/Migrations/ AMApi.Tests/
git commit -m "feat: add AmApiClient with token caching, AppDbContext, initial SQLite migration"
```

---

### Task 5: HealthController（TDD）

**Files:**
- Create: `AMApi.Tests/Integration/HealthEndpointTests.cs`
- Create: `AMApi/Controllers/HealthController.cs`

- [ ] **Step 1: 添加集成测试包**

```bash
dotnet add AMApi.Tests/AMApi.Tests.csproj package Microsoft.AspNetCore.Mvc.Testing
dotnet restore
```

- [ ] **Step 2: 写集成测试（先写，HealthController 尚未实现）**

写入 `AMApi.Tests/Integration/HealthEndpointTests.cs`：

```csharp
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
```

- [ ] **Step 3: 运行测试，确认失败（路由不存在 → 404）**

```bash
dotnet test AMApi.Tests/AMApi.Tests.csproj --filter "ClassName~HealthEndpointTests" 2>&1 | tail -10
```

期望：测试编译通过但失败，原因是 `/api/health` 返回 404。

- [ ] **Step 4: 实现 HealthController**

写入 `AMApi/Controllers/HealthController.cs`：

```csharp
using Microsoft.AspNetCore.Mvc;

namespace AMApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", utc = DateTime.UtcNow });
}
```

- [ ] **Step 5: 运行测试，确认通过**

```bash
dotnet test AMApi.Tests/AMApi.Tests.csproj --filter "ClassName~HealthEndpointTests" -v normal 2>&1 | tail -10
```

期望：`2 passed, 0 failed`。

- [ ] **Step 6: Commit**

```bash
git add AMApi/Controllers/ AMApi.Tests/Integration/
git commit -m "feat: add HealthController with integration tests"
```

---

### Task 6: 前端骨架

**Files:**
- Create: `AMApi/wwwroot/index.html`
- Create: `AMApi/wwwroot/css/common.css`
- Create: `AMApi/wwwroot/js/common.js`
- Create: `AMApi/wwwroot/pages/.gitkeep`

- [ ] **Step 1: 写 common.css**

写入 `AMApi/wwwroot/css/common.css`：

```css
* { margin: 0; padding: 0; box-sizing: border-box; }
body { font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif; background: #f0f2f5; color: #333; min-height: 100vh; }

.header { background: linear-gradient(135deg, #1a73e8 0%, #0d47a1 100%); color: #fff; padding: 24px 32px; }
.header h1 { font-size: 22px; font-weight: 600; }
.header p { font-size: 13px; opacity: .8; margin-top: 4px; }

.container { max-width: 1100px; margin: 0 auto; padding: 32px 24px; }

.category { margin-bottom: 32px; }
.category-title { font-size: 16px; font-weight: 600; color: #555; margin-bottom: 16px; padding-left: 12px; border-left: 4px solid #1a73e8; }

.tool-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 16px; }

.tool-card { background: #fff; border-radius: 10px; padding: 24px; box-shadow: 0 1px 4px rgba(0,0,0,.08); transition: all .2s; text-decoration: none; color: inherit; display: block; border: 2px solid transparent; }
.tool-card:hover { transform: translateY(-2px); box-shadow: 0 6px 20px rgba(0,0,0,.1); border-color: #1a73e8; }
.card-icon { width: 44px; height: 44px; border-radius: 10px; display: flex; align-items: center; justify-content: center; font-size: 22px; margin-bottom: 14px; }
.card-title { font-size: 16px; font-weight: 600; margin-bottom: 6px; color: #222; }
.card-desc { font-size: 13px; color: #777; line-height: 1.5; }
.card-tag { display: inline-block; margin-top: 12px; padding: 2px 8px; border-radius: 3px; font-size: 11px; font-weight: 500; }
.tag-available { background: #e8f5e9; color: #2e7d32; }
.tag-coming { background: #f5f5f5; color: #999; }

.footer { text-align: center; padding: 24px; color: #aaa; font-size: 12px; }
.empty-state { text-align: center; padding: 60px; color: #999; font-size: 14px; background: #fff; border-radius: 10px; box-shadow: 0 1px 4px rgba(0,0,0,.08); }

table { width: 100%; border-collapse: collapse; background: #fff; border-radius: 8px; overflow: hidden; box-shadow: 0 1px 3px rgba(0,0,0,.1); }
th { background: #f8f9fa; padding: 12px 16px; text-align: left; font-size: 13px; color: #555; font-weight: 600; border-bottom: 1px solid #eee; }
td { padding: 12px 16px; font-size: 13px; border-bottom: 1px solid #f0f0f0; }
tr:last-child td { border-bottom: none; }
tr:hover td { background: #f8f9fa; }

.btn { height: 36px; padding: 0 20px; border: none; border-radius: 4px; font-size: 14px; cursor: pointer; }
.btn-primary { background: #1a73e8; color: #fff; }
.btn-primary:hover { background: #1557b0; }
.btn-primary:disabled { background: #ccc; cursor: not-allowed; }

input, select { height: 36px; padding: 0 10px; border: 1px solid #ddd; border-radius: 4px; font-size: 14px; }
input:focus, select:focus { outline: none; border-color: #1a73e8; }
```

- [ ] **Step 2: 写 common.js**

写入 `AMApi/wwwroot/js/common.js`：

```javascript
async function apiFetch(path, options = {}) {
    const response = await fetch(path, {
        headers: { 'Content-Type': 'application/json', ...options.headers },
        ...options,
    });
    if (!response.ok) {
        const text = await response.text();
        throw new Error(`HTTP ${response.status}: ${text}`);
    }
    const ct = response.headers.get('Content-Type') ?? '';
    return ct.includes('application/json') ? response.json() : response.text();
}

function formatDate(isoString) {
    if (!isoString) return '-';
    return new Date(isoString).toLocaleString('zh-CN', { hour12: false });
}

function showError(container, message) {
    container.innerHTML = `<div class="empty-state" style="color:#d93025">${message}</div>`;
}
```

- [ ] **Step 3: 写 index.html**

写入 `AMApi/wwwroot/index.html`：

```html
<!DOCTYPE html>
<html lang="zh-CN">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>AM 数据分析中心</title>
    <link rel="stylesheet" href="/css/common.css">
</head>
<body>
    <div class="header">
        <h1>AM 数据分析中心</h1>
        <p>数据分析工具统一入口</p>
    </div>
    <div class="container">
        <!--
        新增功能模块时，在此添加卡片，例：
        <div class="category">
            <div class="category-title">订单分析</div>
            <div class="tool-grid">
                <a class="tool-card" href="/pages/order-analysis.html">
                    <div class="card-icon" style="background:#e3f2fd;color:#1a73e8">📦</div>
                    <div class="card-title">订单分析</div>
                    <div class="card-desc">描述文字</div>
                    <span class="card-tag tag-available">可用</span>
                </a>
            </div>
        </div>
        -->
        <div class="empty-state">暂无功能模块，后续按需添加</div>
    </div>
    <div class="footer">AM Data Platform · Powered by ASP.NET Core</div>
    <script src="/js/common.js"></script>
</body>
</html>
```

- [ ] **Step 4: 创建 pages 目录占位符**

```bash
mkdir -p /home/jarvan.yan/AMCode/AMApi/wwwroot/pages
touch /home/jarvan.yan/AMCode/AMApi/wwwroot/pages/.gitkeep
```

- [ ] **Step 5: 启动应用，手动验证**

```bash
dotnet run --project AMApi/AMApi.csproj
```

访问以下地址验证（端口见启动日志）：
- `http://localhost:5000` → 显示 "AM 数据分析中心" 主页
- `http://localhost:5000/api/health` → 返回 `{"status":"ok","utc":"..."}`
- `http://localhost:5000/swagger` → Swagger UI（Development 环境）

确认无误后 Ctrl+C 停止。

- [ ] **Step 6: Commit**

```bash
git add AMApi/wwwroot/
git commit -m "feat: add frontend skeleton (index.html, common.css, common.js)"
```

---

### Task 7: 全量测试 + 最终提交

**Files:** 无新增

- [ ] **Step 1: 运行全部测试**

```bash
dotnet test
```

期望：所有测试通过。

如遇集成测试因 `AmApiClient` 尝试刷新 token 而失败（仅在测试环境触发了需要 token 的端点时），这不影响本框架阶段——健康检查端点不依赖 `AmApiClient`。

- [ ] **Step 2: 最终 commit**

```bash
git status
git add -A
git commit -m "chore: scaffold complete — AMApi framework ready for feature iteration"
```

---

## 后续功能模块扩展方式（不在本计划内）

每次新增功能模块，步骤如下：

1. **后端**：新建 `AMApi/Controllers/XxxController.cs`，在 `AmApiClient` 加 `GetXxxAsync(...)` 方法，按需新建 `AMApi/Models/Xxx*.cs`
2. **数据库**：如需新表，`dotnet ef migrations add AddXxxTable --project AMApi/AMApi.csproj`，启动后自动迁移
3. **前端**：新建 `AMApi/wwwroot/pages/xxx.html`，在 `index.html` 的卡片区加入口卡片
