# 账单助手 · 背面双击自动记账 (Bill Tracker)

iPhone 背面轻点两下 → 自动截屏 → 上传到本服务 → Claude 视觉模型识别账单 → 自动记账。

在支付成功页 / 订单 / 小票界面 **轻点手机背面两下**，App 会自动弹出<strong>确认页</strong>——
核对 AI 识别出的商家 / 金额 / 类别，点「确认保存」才真正记入账单。可「添加到主屏幕」当原生 App 一样用（PWA）。

<p align="center">
  <b>截屏</b> → <b>上传</b> → <b>AI 识别</b> → <b>确认订单</b> → <b>入库 + 统计</b>
</p>

## 为什么是 H5 / PWA，而不是原生 App

iPhone 的「背面双击」只能触发『快捷指令』，无法直接唤起自定义原生 App 的页面；而原生 iOS App 需要
Mac + Xcode + 苹果开发者账号才能构建上架。本方案用 **快捷指令截图上传 + H5 确认页** 打通全流程，
并把网页做成 **PWA**（可添加到主屏幕、有图标、全屏运行），体验接近原生 App，且开箱即用、无需上架。

## 它是怎么工作的

```
iPhone 背面双击 (辅助功能)
      │  运行快捷指令
      ▼
拍摄屏幕快照 ──POST 图片──▶  Bill Tracker 服务  ──▶  Claude 视觉模型
                                   │                     │ 提取结构化账单
                                   │◀────────────────────┘
                                   ▼
                          写入 data/bills.json
                                   │
                                   ▼
                     网页仪表盘（累计支出 / 分类占比 / 明细）
```

- **前端**（`public/`）：移动端友好的仪表盘 + 确认页 + PWA。仪表盘展示累计支出、分类占比条形图、
  账单明细，顶部高亮「待确认」草稿；确认页（`confirm.html`）用于核对并保存。支持拖拽 / 粘贴 / 点选上传截图。
- **后端**（`src/`）：Express 服务，接收截图（支持表单文件、原始图片正文、JSON base64 三种上传方式），
  调用 Claude 视觉模型提取 `商家 / 金额 / 货币 / 日期 / 类别 / 支付方式 / 明细`，先存为
  **待确认草稿**，用户确认后才计入统计。数据存入 JSON 文件。
- **iOS 快捷指令**：把「背面双击」绑定到一个截屏并上传的快捷指令。配置指南见
  [`public/docs/ios-shortcut.html`](public/docs/ios-shortcut.html)（服务启动后访问 `/docs/ios-shortcut.html`）。

## 本地运行

前置：安装 [Node.js](https://nodejs.org) 18 以上（推荐 20/22），会自带 `npm`。

```bash
# 拿到代码（若还没 clone）
git clone https://github.com/egodly/cc-haha.git
cd cc-haha
git checkout claude/iphone-double-tap-bill-app-78qlg9

cd apps/bill-tracker
npm install
```

**最快体验（离线 Mock，无需 key、不联网）——先跑这个确认能用：**

```bash
cp .env.example .env     # 打开 .env，把第一行改成 BILL_PROVIDER=mock
npm start
```

打开 <http://localhost:3000>，拖入 / 粘贴任意图片，就会走「上传 → 确认页 → 入库」全流程
（Mock 会轮流给出瑞幸 / 美团 / 滴滴 / 京东 / 中国移动 的示例账单）。

**真机识别：** 在 `.env` 里改用 Claude 或某个免费视觉接口即可（见下）。改完重启 `npm start`。

> `.env` 会被自动加载（内置 dotenv），所以配置只需写进 `.env`，不用在命令行手动设环境变量——
> Windows / macOS / Linux 都一样。`.env` 已被 gitignore，不会提交。

三种供应商，改 `.env` 里的 `BILL_PROVIDER` 切换：

| 值 | 说明 | 需要什么 |
| --- | --- | --- |
| `mock` | 离线演示，返回内置示例账单 | 无 |
| `anthropic` | Claude 官方 | `ANTHROPIC_API_KEY` |
| `openai` | 任意 OpenAI 兼容接口（多有免费额度） | `LLM_BASE_URL` / `LLM_API_KEY` / `LLM_MODEL` |

### 换用免费视觉模型（可选，推荐测试用）

默认走 Claude。想用**有免费额度**的接口测试（尤其中文账单，国产模型往往更准），
把 `BILL_PROVIDER` 设为 `openai`，再填 OpenAI 兼容的三件套即可，一套代码适配全部：

| 供应商 | `LLM_BASE_URL` | `LLM_MODEL` | 免费情况 |
| --- | --- | --- | --- |
| 智谱 GLM | `https://open.bigmodel.cn/api/paas/v4` | `glm-4v-flash` | 该模型完全免费，中文强 |
| 通义千问 Qwen | `https://dashscope.aliyuncs.com/compatible-mode/v1` | `qwen-vl-max` | 有免费额度，中文强 |
| 硅基流动 | `https://api.siliconflow.cn/v1` | `Qwen/Qwen2.5-VL-7B-Instruct` | 注册送额度 |
| Google Gemini | `https://generativelanguage.googleapis.com/v1beta/openai` | `gemini-2.0-flash` | 免费额度大方 |
| Groq | `https://api.groq.com/openai/v1` | `llama-3.2-11b-vision-preview` | 免费、极快 |
| OpenRouter | `https://openrouter.ai/api/v1` | `qwen/qwen-2-vl-7b-instruct:free` | `:free` 免费模型 |

```bash
BILL_PROVIDER=openai
LLM_BASE_URL=https://open.bigmodel.cn/api/paas/v4
LLM_API_KEY=你的key
LLM_MODEL=glm-4v-flash
```

完整清单见 `.env.example`。

### 让 iPhone 能访问

手机与电脑需在同一 Wi-Fi。服务启动时终端会打印上报接口地址，把其中的 IP 填进快捷指令：

```
POST http://<你的电脑IP>:3000/api/bills/analyze?source=backtap
```

完整的「背面双击 + 快捷指令」图文配置见 `/docs/ios-shortcut.html`。

## API

| 方法 & 路径 | 说明 |
| --- | --- |
| `POST /api/bills/analyze` | 上传截图并识别，存为**待确认草稿**。支持 multipart 文件字段、`Content-Type: image/*` 原始正文、或 JSON `{ "image": "<base64 或 data URI>" }`。返回 `{ ok, summary, confirmUrl, bill }`，`confirmUrl` 为确认页地址。 |
| `POST /api/bills/:id/confirm` | 确认草稿：可带上修正后的字段，标记为已确认并计入统计。 |
| `GET /api/bills` | 列出账单，默认只返回已确认；`?status=pending\|confirmed\|all` 过滤。响应含 `pendingCount`。 |
| `GET /api/bills/:id` | 单条账单。 |
| `PATCH /api/bills/:id` | 修正字段（`merchant/total/currency/date/category/paymentMethod/note`），不改变状态。 |
| `DELETE /api/bills/:id` | 删除一条账单及其截图。 |
| `GET /api/stats` | 汇总（仅已确认）：总笔数、总金额、分类金额、按月金额。 |

`?source=` 用于标记来源（`backtap` / `upload` / `api`），仅作记录。

## 数据存储

账单存在 `data/bills.json`，截图存在 `data/images/`，均已在 `.gitignore` 中忽略，不会提交。
删除某条账单会一并删除对应截图。

## 技术栈

- Node.js + Express + TypeScript（用 `tsx` 运行，无需预编译；`npm run build` 可产出 `dist/`）
- `@anthropic-ai/sdk` — Claude 视觉模型识别账单
- 无数据库、无原生依赖，JSON 文件存储，随处可跑

## 隐私

截图与识别结果只保存在你自己运行服务的机器上。图片会发送给 Anthropic 用于识别（与调用任何云端 AI 一致），
除此之外不上传任何第三方。
