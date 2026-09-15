# 电脑端（Web Admin）

Vue 3 + Element Plus + Vite。面向日常办公与集中处理：提交/查看工单，管理员分配、处理、统计，支持小程序扫码登录。

## 运行

```bash
npm install
npm run dev      # http://localhost:5173，/api 已代理到后端 http://localhost:5080
```

先启动后端（见 `../../backend`）。默认管理员：`admin` / `Admin@123`。

## 目录

- `src/api/` —— Axios 封装、后端枚举映射
- `src/store/` —— Pinia 用户状态（令牌、角色）
- `src/views/` —— 登录（含扫码）、工单列表/详情/提交、统计
- `src/router/` —— 路由与登录守卫

## 说明

- 扫码登录：本页生成短时二维码（内容 `portal-login:<token>`），小程序扫码并确认后本页轮询换取令牌。
- 附件通过 `POST /api/attachments` 预上传拿到 id，再随工单/回复提交。
