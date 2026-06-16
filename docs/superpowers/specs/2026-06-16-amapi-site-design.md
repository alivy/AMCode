# AMAPI 站点设计文档

**日期：** 2026-06-16  
**技术栈：** C# / ASP.NET Core + 静态 HTML + 原生 JS  
**定位：** 内部数据分析工具站，功能逐步迭代扩展

---

## 目标

构建一个全新的独立站点，作为数据分析工具的统一入口。初期搭建框架骨架，后续按需逐步添加功能模块（订单分析、用户行为、API 调用统计、日志分析等）。无需用户认证。

---

## 后端架构

**框架：** ASP.NET Core，Controller-based API

```
AMApi/
├── AMApi.csproj
├── Program.cs                  # 注册服务、中间件、静态文件路由
├── appsettings.json            # 上游 AM API 地址、ApiKey、SQLite 路径等配置
├── appsettings.Development.json
├── Controllers/                # 按功能模块分 Controller，后续按需添加
├── Services/
│   └── AmApiClient.cs          # 统一 HttpClient，封装对 a-webapi 的调用
├── Models/                     # 请求/响应 DTO，按功能模块组织
└── DB/
    └── amapi.db                # SQLite 数据库文件（运行时生成）
```

**关键设计决策：**
- `Program.cs` 启用静态文件中间件 + Controller 路由，保持精简
- `AmApiClient` 通过 `IHttpClientFactory` 注入，统一管理 BaseUrl、超时、错误处理
- `AmApiClient` 内部负责机器级 token 管理（DidSSO client credentials / refresh token），对 Controller 层透明；站点本身不要求用户登录
- SQLite 数据库文件存放于 `DB/amapi.db`，路径写入 `appsettings.json`，使用 EF Core + SQLite provider；初期表结构按功能模块逐步添加迁移
- 新增功能只需添加对应 Controller + Service 方法，不改动主干

---

## 前端架构

**技术：** 静态 HTML + 原生 JS，由 ASP.NET Core 静态文件中间件托管

```
wwwroot/
├── index.html              # 主导航页，以卡片列表展示所有功能入口
├── css/
│   └── common.css          # 共用样式：卡片、表格、按钮、布局
├── js/
│   └── common.js           # 共用工具：fetch 封装、日期格式化、分页等
└── pages/                  # 每个功能模块独立 HTML 页面，后续按需添加
```

**关键设计决策：**
- `index.html` 是唯一入口，新增功能模块只需在此页加一张卡片
- `common.css` / `common.js` 提取共用逻辑，避免每个页面重复实现
- 每个功能页面自包含，页面间无耦合

---

## 数据流

```
浏览器 → 静态页面 (wwwroot)
浏览器 → /api/{module}/{action} → Controller → AmApiClient → a-webapi.didaadmin.com
```

---

## 扩展方式

每次新增功能模块，只需：
1. 后端：新建 `Controllers/XxxController.cs` + `Models/Xxx*.cs`，在 `AmApiClient` 加对应方法
2. 前端：新建 `wwwroot/pages/xxx.html`，在 `index.html` 加入口卡片

---

## 不在本期范围内

- 用户认证（后续按需引入）
- 具体功能模块实现（框架搭好后逐步迭代）
