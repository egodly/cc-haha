# 浏览器插件（MV3 + Vue）

使用网页系统时直接报障：快速描述问题，可选附带当前网页地址、标题和截图，提交前允许预览、删改。

## 运行

```bash
npm install
npm run build     # 产出 dist/
# Chrome：打开 chrome://extensions → 开启开发者模式 → 加载已解压的扩展程序 → 选择 dist/
# 开发热更新： npm run dev（@crxjs 支持 HMR）
```

## 说明

- 采集：`chrome.tabs.query` 取当前标签页 URL/标题；截图由后台 `chrome.tabs.captureVisibleTab` 完成（用户在弹窗内勾选触发）。
- 登录：独立登录绑定入口（此处示例为账号密码），登录后令牌存于 `chrome.storage`，避免每次报障重新登录；后续可接入小程序扫码确认。
- 提交：截图先经 `POST /api/attachments` 上传为附件，再随工单（类型=网页/业务系统，来源=插件）提交。
- 生产环境需将 `manifest.json` 的 `host_permissions` 和 `src/api.js` 的 `BASE` 改为正式后端域名。
