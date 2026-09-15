# 架构说明

## 总览

```
 小程序(uni-app)     电脑端(Vue3+ElementPlus)     浏览器插件(MV3+Vue)
      │                      │                          │
      └──────────────┬───────┴───────────┬──────────────┘
                     │  HTTPS / JWT       │
              ┌──────▼────────────────────▼──────┐
              │        统一后端 .NET 10 API        │
              │  Auth · Tickets · Attachments ·   │
              │  Admin · Stats（Minimal API）      │
              └───┬───────────────┬───────────┬───┘
                  │               │           │
              ┌───▼───┐      ┌────▼────┐  ┌───▼────────┐
              │ MySQL │      │  Redis  │  │ 私有文件存储 │
              │(EF)   │      │(二维码/ │  │(鉴权下载)   │
              └───────┘      │ 会话)   │  └────────────┘
                             └─────────┘
```

## 后端分层

- **Domain**：实体（User/Department/Ticket/TicketEvent/Attachment）与枚举（状态、类型、角色…）。
- **Infrastructure**
  - `Data`：`AppDbContext`、初始化与种子。
  - `Storage`：`IFileStorage` 抽象 + 本地私有磁盘实现（防路径穿越、随机化对象键）。
  - `Sessions`：`ITempStore`（Redis / 进程内）+ `QrLoginService`（扫码登录）+ `AuthSessionStore`（服务端会话）。
- **Auth**：`JwtTokenService` 签发令牌（含 sid 会话标识），`ICurrentUser` 从 Claims 读取身份。
- **Services**：`TicketService`（状态机、编号生成、按角色的可见范围）、`Mapping`（实体→DTO）。
- **Features**：按领域分组的 Minimal API 端点。
- **Program.cs**：组合根（DI、鉴权、CORS、OpenAPI、路由）。

## 扫码登录时序

```
电脑端                        后端                         小程序(已登录)
  │  POST /auth/qr             │                                │
  │──────────────────────────>│  生成 token(2min,一次性) 存Redis │
  │<── token ─────────────────│                                │
  │  展示二维码 portal-login:token  │                                │
  │  GET /auth/qr/{token} 轮询  │           扫码 ───────────────> │
  │                            │<── POST /auth/qr/{token}/scan ──│  (Scanned)
  │                            │<── POST /auth/qr/{token}/confirm│  (Confirmed)
  │  POST /auth/qr/{token}/exchange                              │
  │──────────────────────────>│  消费 token → 建会话 → 签发 JWT   │
  │<── accessToken + user ─────│                                │
```

## 会话与登出

- 令牌为 JWT，内含 `sid`（服务端会话标识）。
- 每次请求在 `OnTokenValidated` 校验会话仍存在（支持主动注销、到期退出），并滑动续期。
- `POST /auth/logout` 删除服务端会话，令牌随即失效。

## 多租户

- 每个业务实体实现 `ITenantScoped`（带 `TenantId`）。`AppDbContext` 通过 EF Core **全局查询过滤器** `HasQueryFilter(e => e.TenantId == _tenantId)` 自动按当前租户过滤，`SaveChanges` 时自动为新增实体打上当前租户标记。
- 租户由令牌 `tid` 决定；`ITenantContext` 从 JWT 读取，注入 `AppDbContext` 构造函数。
- 登录/绑定携带 `tenantCode` 解析租户（微信 openId 全局唯一，可反查）；未认证的查询（登录、绑定、扫码换取令牌）使用 `IgnoreQueryFilters()` 并显式按租户过滤。
- `Tenant` 表本身不受过滤器约束；平台管理员经 `/api/platform/tenants` 跨租户管理。
- 唯一约束改为租户内唯一：部门名 `(TenantId, Name)`、工单号 `(TenantId, Code)`；`WeChatOpenId` 保持全局唯一。

## 权限模型

现状是新老两套并存，正在从前者过渡到后者：

### 老的：写死三档（工单/统计/用户与部门管理端点仍在用，驱动现有电脑端）

| 角色 | 范围 | 额外能力 |
| --- | --- | --- |
| 平台管理员 PlatformAdmin | 跨租户 | 创建/停用租户、创建租户首位管理员 |
| 管理员 Admin（租户内） | 本租户全部 | 分配、优先级、用户/部门管理、统计 |
| 处理人员 Handler | 分配给自己的 + 自己提交的 | 状态流转、处理记录、关联重复 |
| 员工 Employee | 自己提交的 | 补充、回复、确认、重开 |

`User.Role` 单选枚举 + `ICurrentUser.IsAdmin/IsHandler` 两个级联布尔值，端点里散落 `if (!me.IsXxx) return Forbid();`。平台管理员是独立的 `IsPlatformAdmin` 标志，跨租户，不属于这套租户内角色体系。

### 新的：模块 / 权限点 / 角色（`Domain/Entities/{Module,Permission,Role,RolePermission,UserRoleAssignment}.cs`）

- **权限点**（`Permission`）：代码里显式引用的常量目录，如 `admin:user:manage`、`ticket:handle`，按模块（`Module`）归组。系统内置，不开放新增/删除。
- **角色**（`Role`）：租户内可自定义的权限点集合，`ITenantScoped`。每个租户创建时自动植入三个系统角色（`employee`/`handler`/`admin`），权限勾选与上面老的三档完全对齐；系统角色不可删除，但权限勾选、名称可以改。租户管理员也可以另建自定义角色。
- **用户—角色**：多对多（`UserRoleAssignment`），一个用户可同时拥有多个角色，实际权限＝其名下所有角色权限的并集，由 `IPermissionService.HasAsync/GetAllAsync` 计算。
- **老新同步**：`Infrastructure/Data/RbacSeeder.SyncLegacyRoleAsync` 在用户创建/改老角色时，自动把对应的系统角色（employee/handler/admin 三选一）同步进新表，升级/降级会互斥切换，不留旧档；不影响另外手动挂的自定义角色。
- **模块启停**：`TenantModule` 记录某租户对某模块的启用状态，系统模块（ticket/admin/platform/stats）不可关闭，留给后续真正的可选模块用。
- **管理接口**：`Features/RbacEndpoints.cs`（`/api/admin/modules|permissions|roles`、`/api/admin/users/{id}/roles`、`/api/me/permissions`），是第一批用 `IPermissionService.HasAsync(me.UserId, "admin:role:manage")` 校验而非写死判断的端点。

> 工单/统计/既有的用户与部门管理端点暂未迁移到新权限点校验，行为与之前完全一致（零改动，现有电脑端不受影响）；后续要把散落的 `IsAdmin`/`IsHandler` 换成 `HasPermission()`，是纯粹的机械替换。

所有可见范围先经租户过滤器隔离，再按角色/权限约束。内部处理记录（`IsInternal`）对员工不可见；附件通过鉴权端点下载，未关联工单时仅上传者可见。

## 数据库结构变更

原来靠 `EnsureCreated` 建表（只能从零建，不能给已有库加表/改列）。现已引入 EF Core Migrations（`Migrations/`），`Program.cs` 启动时无条件跑 `db.Database.MigrateAsync()`（幂等，已是最新结构时什么都不做）；`Seed:RunOnStartup` 只控制"要不要植入/回填数据"（默认租户、管理员、RBAC 目录与角色回填），不再控制建表本身。新增/改表结构走 `dotnet ef migrations add <Name>`（设计期用 `DesignTimeDbContextFactory` 构造 DbContext，不需要真连上数据库）。
