# 账单助手 · 背面双击自动记账 (Bill Tracker)

iPhone 背面轻点两下 → 自动截屏 → 上传到本服务 → Claude 视觉模型识别账单 → 自动记账。

日常使用时你不需要打开任何 App：在支付成功页 / 订单 / 小票界面 **轻点手机背面两下**，
几秒后就会收到「已记录」通知，账单自动出现在网页列表里。

<p align="center">
  <b>截屏</b> → <b>上传</b> → <b>AI 识别商家/金额/类别/日期</b> → <b>入库 + 统计</b>
</p>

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

- **前端**（`public/`）：移动端友好的仪表盘，展示累计支出、分类占比条形图、账单明细，
  并支持拖拽 / 粘贴 / 点选上传截图用于测试。
- **后端**（`src/`）：Express 服务，接收截图（支持表单文件、原始图片正文、JSON base64 三种上传方式），
  调用 Claude 视觉模型提取 `商家 / 金额 / 货币 / 日期 / 类别 / 支付方式 / 明细`，存入 JSON 文件。
- **iOS 快捷指令**：把「背面双击」绑定到一个截屏并上传的快捷指令。配置指南见
  [`public/docs/ios-shortcut.html`](public/docs/ios-shortcut.html)（服务启动后访问 `/docs/ios-shortcut.html`）。

## 快速开始

```bash
cd apps/bill-tracker
cp .env.example .env        # 填入 ANTHROPIC_API_KEY
npm install
npm start                   # 用 tsx 直接运行 TypeScript
```

打开 <http://localhost:3000>。拖入或粘贴一张账单截图即可看到识别与入库效果。

> 未配置 `ANTHROPIC_API_KEY` 时，页面和列表照常可用，但 `/api/bills/analyze` 会返回 503。

### 让 iPhone 能访问

手机与电脑需在同一 Wi-Fi。服务启动时终端会打印上报接口地址，把其中的 IP 填进快捷指令：

```
POST http://<你的电脑IP>:3000/api/bills/analyze?source=backtap
```

完整的「背面双击 + 快捷指令」图文配置见 `/docs/ios-shortcut.html`。

## API

| 方法 & 路径 | 说明 |
| --- | --- |
| `POST /api/bills/analyze` | 上传截图并识别记账。支持 multipart 文件字段、`Content-Type: image/*` 原始正文、或 JSON `{ "image": "<base64 或 data URI>" }`。返回 `{ ok, summary, bill }`。 |
| `GET /api/bills` | 列出全部账单（按时间倒序）。 |
| `GET /api/bills/:id` | 单条账单。 |
| `PATCH /api/bills/:id` | 修正字段（`merchant/total/currency/date/category/paymentMethod/note`）。 |
| `DELETE /api/bills/:id` | 删除一条账单及其截图。 |
| `GET /api/stats` | 汇总：总笔数、总金额、分类金额、按月金额。 |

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
