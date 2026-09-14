# 内部问题反馈与处理系统

公司内部问题反馈与处理系统。采用「小程序 ＋ 电脑端 ＋ 浏览器插件」三入口，统一账号、工单和处理记录。先解决 Webex、业务系统及日常 IT 问题，后续再扩展内部办公功能。

> 本目录是一个独立的内网项目，与仓库中的其他工程互不影响。

## 三个使用入口

| 入口 | 主要功能 | 使用场景 |
| --- | --- | --- |
| 小程序（uni-app + Vue 3） | 扫码登录电脑端、提交问题、拍照上传、查看进度、回复及确认解决 | 随时反馈、现场拍照 |
| 电脑端（Vue 3 + Element Plus） | 提交详细问题、查看工单；管理员分配、处理、统计 | 日常办公及集中处理 |
| 浏览器插件（MV3 + Vue） | 快速描述问题，选择附带当前网页地址、标题和截图 | 使用网页系统时直接报障 |

三个入口提交的问题进入**同一工单中心**，员工可跨端继续补充和跟进。

## 技术架构

| 部分 | 技术 | 目录 |
| --- | --- | --- |
| 小程序 | uni-app + Vue 3 | `clients/miniprogram` |
| 电脑端 | Vue 3 + Element Plus | `clients/web-admin` |
| 浏览器插件 | MV3 + Vue（Vite + @crxjs） | `clients/browser-extension` |
| 统一后端 | .NET 10（最新 LTS）Web API + MySQL | `backend` |
| 登录凭证及临时状态 | Redis（未配置回退进程内） | `backend` |
| 附件 | 私有文件存储，鉴权访问 | `backend` |

> 原方案后端为 Laravel，按需求调整为**最新 LTS 的 .NET（.NET 10）** 实现。

详见 [docs/architecture.md](docs/architecture.md)、[docs/api.md](docs/api.md)、[docs/roadmap.md](docs/roadmap.md)。

## 快速开始

### 方式一：Docker 一键起后端 + MySQL + Redis（推荐用于测试）

```bash
docker compose up -d --build
# 后端 http://localhost:5080/health ；OpenAPI http://localhost:5080/openapi/v1.json
# 默认管理员 admin / Admin@123（开发环境自动建表并植入）
```

### 方式二：本地直跑后端

1. **后端**（见 [backend/README.md](backend/README.md)，需 .NET 10 SDK + MySQL）

   ```bash
   cd backend/src/IntranetFeedback.Api && dotnet run   # http://localhost:5080
   ```

   开发环境自动建表并植入默认管理员 `admin / Admin@123`。

2. **电脑端**

   ```bash
   cd clients/web-admin && npm install && npm run dev   # http://localhost:5173
   ```

3. **小程序 / 插件**：见各自 README。

## 工单状态机

```
待处理 → 处理中 → 等待员工补充 / 等待服务商 → 待确认 → 已关闭
                                                  ↑（问题仍在可重新打开）
```

- 管理员分配负责人、设置优先级
- 负责人记录排查过程、解决方案及服务商工单号
- 员工随时补充信息、查看进展；完成后由员工确认
- 支持关联重复问题，集中跟进共同故障

## 权限

- 员工：默认只看自己的工单
- 处理人员：查看/处理分配给自己的工单
- 管理员：按授权查看和管理全部工单

客户号码与附件同样受权限控制（附件走鉴权下载；内部处理记录对员工不可见）。

## 实施顺序

- **第一阶段（本次范围）**：员工身份绑定、扫码登录、报障、处理与回复，以及插件快速提交 —— 让整个流程可用。
- **第二阶段**：通知（站内记录 + 小程序订阅消息作补充）、统计增强、重复问题关联、知识库，再按需对接 Webex 通话数据。

> 系统负责收集问题、保留现场和推进解决；Webex 通话质量诊断仍由其管理后台及服务商配合完成。
