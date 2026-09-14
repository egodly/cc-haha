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
  │  展示二维码 ifs-login:token  │                                │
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

## 权限模型

| 角色 | 工单可见范围 | 额外能力 |
| --- | --- | --- |
| 员工 Employee | 自己提交的 | 补充、回复、确认、重开 |
| 处理人员 Handler | 分配给自己的 + 自己提交的 | 状态流转、处理记录、关联重复 |
| 管理员 Admin | 全部 | 分配、优先级、用户/部门管理、统计 |

内部处理记录（`IsInternal`）对员工不可见；附件通过鉴权端点下载，未关联工单时仅上传者可见。
