# 统一后端（.NET 10 + MySQL + Redis）

公司内网门户的统一 API：通用底座（多租户账号 / 扫码登录 / 权限 / 附件）+ 业务模块。**工单**是首个业务模块，三个入口（小程序 / 电脑端 / 浏览器插件）提交的问题进入同一工单中心。

- 运行时：**.NET 10（最新 LTS）** + ASP.NET Core Minimal API
- 数据库：MySQL（EF Core + Pomelo）
- 登录凭证 / 临时状态：Redis（未配置时回退进程内，仅单实例开发）
- 附件：私有本地存储，鉴权下载
- 鉴权：JWT + 服务端会话（支持主动注销、到期退出、滑动续期）
- **多租户**：所有业务数据按租户隔离（EF Core 全局查询过滤器 + 写入自动打标），令牌内含 `tid`；平台管理员可跨租户管理租户

## 多租户

- 每条业务数据都带 `TenantId`，通过 EF Core 全局查询过滤器按当前登录租户自动过滤，写入时自动打标，避免越权。
- 登录/绑定需带 `tenantCode`（微信登录除外——openId 全局唯一，可反查租户）。令牌携带 `tid`，请求内 `AppDbContext` 据此隔离。
- **平台管理员**（`IsPlatformAdmin`，令牌 `pa=1`）可通过 `/api/platform/tenants` 创建/停用租户并创建其首位管理员；区别于租户内的业务管理员（`Role=Admin`）。
- 默认种子：租户 `default` + 平台管理员 `admin`（可用 `Seed:TenantCode` / `Seed:TenantName` / `Seed:AdminPassword` 覆盖）。

## 前置

- .NET 10 SDK
- MySQL 8.x（或兼容）
- Redis（可选，生产必备）

## 运行

```bash
cd src/Intranet.Portal.Api
# 按需修改 appsettings.Development.json 的连接串
dotnet run
# 默认 http://localhost:5080
# 开发环境自动建表并植入默认管理员：admin / Admin@123（见 Seed:AdminPassword）
# OpenAPI 文档： http://localhost:5080/openapi/v1.json
```

`requests.http` 提供了可直接执行的接口示例（VS Code REST Client / Rider）。

## 配置项（appsettings.json）

| 键 | 说明 |
| --- | --- |
| `ConnectionStrings:MySql` | MySQL 连接串 |
| `ConnectionStrings:Redis` / `Redis:ConnectionString` | Redis 连接串，留空则用进程内临时存储 |
| `Jwt:SigningKey` | JWT 签名密钥（≥32 字节，生产必须覆盖） |
| `Jwt:AccessTokenMinutes` | 访问令牌有效期 |
| `Storage:Local:RootPath` | 私有附件存储根目录 |
| `Auth:AllowDevWeChatOpenId` | 允许开发环境直接用 openId 登录（生产关闭） |
| `Cors:Origins` | 允许的前端来源白名单（留空开发放开） |
| `Seed:AdminPassword` | 首次启动创建的管理员初始密码 |

## 目录

```
src/Intranet.Portal.Api/
  Domain/            实体与枚举
  Infrastructure/
    Data/            EF Core DbContext、初始化/种子
    Storage/         私有文件存储抽象与本地实现
    Sessions/        Redis/内存临时存储、二维码登录、会话
  Auth/              JWT、当前用户
  Contracts/         请求/响应 DTO
  Services/          工单业务（状态机、权限范围、映射）
  Features/          Minimal API 端点分组
  Program.cs         组合根
```

## 生产化 TODO

- 用 EF Core 迁移替代开发期 `EnsureCreated`：`dotnet ef migrations add Init && dotnet ef database update`
- 微信 `jscode2session` 换取 openId（当前开发环境用 openId 直登占位）
- 附件切换到对象存储（实现 `IFileStorage`），并做病毒扫描/类型白名单
- 通知（站内记录 + 小程序订阅消息）、知识库、Webex 通话数据对接（第二阶段）
- 敏感字段（如客户号码）在 DTO 层按权限做字段级脱敏
