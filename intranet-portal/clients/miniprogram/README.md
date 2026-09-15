# 小程序端（uni-app + Vue 3）

随时反馈、现场拍照，扫码登录电脑端，查看进度、回复及确认解决。

## 运行

推荐用官方模板初始化依赖（uni-app 版本随 HBuilderX / CLI 更新频繁）：

```bash
npm install
npm run dev:mp-weixin   # 生成 dist/dev/mp-weixin，用微信开发者工具打开
# 或 H5 预览： npm run dev:h5
```

若依赖版本报错，可用官方脚手架对齐版本：`npx degit dcloudio/uni-preset-vue#vite my-app`，再把 `src/` 覆盖进去。

## 关键流程

- 登录：`uni.login` 取 code → `POST /api/auth/wechat`；未绑定则填写信息 `POST /api/auth/bind` 等待管理员审核。
  开发环境可开启后端 `Auth:AllowDevWeChatOpenId` 后直接用 openId 登录。
- 扫码登录电脑端：`uni.scanCode` 解析 `portal-login:<token>` → `scan` → 弹窗确认 → `confirm`。
- 报障：类型 + 描述 + 影响程度 + 类型相关补充字段 + 拍照上传（`uni.chooseImage` → `uni.uploadFile`）。

## 配置

`src/api/index.js` 中 `BASE` 改为后端地址；小程序需在微信公众平台配置 request/uploadFile 合法域名（https）。
