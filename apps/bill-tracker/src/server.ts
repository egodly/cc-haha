// Bill Tracker server: receives screenshots, analyzes them with Claude, records bills.
// Load .env first so env vars are set before analyzer reads them at import time.
import "dotenv/config";
import express, { type Request, type Response } from "express";
import multer from "multer";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import crypto from "node:crypto";
import { fileURLToPath } from "node:url";
import { analyzeBill, analyzeBillText, detectMediaType, mediaTypeFromExt, hasCredentials, credentialHint, dbg } from "./analyzer.js";
import { addBill, deleteBill, getBill, listBills, updateBill, IMAGE_DIR } from "./store.js";
import type { Bill } from "./types.js";

const here = path.dirname(fileURLToPath(import.meta.url));
const PUBLIC_DIR = path.resolve(here, "..", "public");
const PORT = Number(process.env.PORT || 3000);
// Bind to all interfaces so the phone on the same Wi-Fi can reach it (not just localhost).
const HOST = process.env.HOST || "0.0.0.0";
const MAX_BYTES = 15 * 1024 * 1024; // 15MB, matches Claude's request cap headroom

/** All non-internal IPv4 addresses — what the phone should point the Shortcut at. */
function lanAddresses(): string[] {
  const out: string[] = [];
  for (const ifaces of Object.values(os.networkInterfaces())) {
    for (const i of ifaces || []) {
      if (i.family === "IPv4" && !i.internal) out.push(i.address);
    }
  }
  return out;
}

const app = express();
const upload = multer({ storage: multer.memoryStorage(), limits: { fileSize: MAX_BYTES } });

// Raw image bodies (Shortcuts "Get Contents of URL" can POST the screenshot directly).
app.use(express.raw({ type: ["image/*", "application/octet-stream"], limit: MAX_BYTES }));
app.use(express.json({ limit: MAX_BYTES }));
// Plain-text bodies (Shortcuts can POST OCR'd text directly).
app.use(express.text({ type: ["text/*"], limit: MAX_BYTES }));

const ext = (media: string) => (media === "image/jpeg" ? "jpg" : media.split("/")[1] || "png");

/** Persist the screenshot bytes and return a relative URL, or undefined on failure. */
function saveImage(buf: Buffer, media: string, id: string): string | undefined {
  try {
    const file = path.join(IMAGE_DIR, `${id}.${ext(media)}`);
    fs.writeFileSync(file, buf);
    return `/images/${path.basename(file)}`;
  } catch {
    return undefined;
  }
}

/** Pull image bytes out of whichever way the client sent them. */
function extractImage(req: Request): { buf: Buffer; media: string } | null {
  // multipart/form-data (any field name). upload.any() populates req.files (array);
  // upload.single() would use req.file — support both.
  const files = (req as any).files as Express.Multer.File[] | undefined;
  const file =
    ((req as any).file as Express.Multer.File | undefined) ||
    (Array.isArray(files) ? files.find((f) => f.buffer?.length) : undefined);
  if (file?.buffer?.length) {
    const media =
      mediaTypeFromExt(path.extname(file.originalname)) ||
      (file.mimetype?.startsWith("image/") ? file.mimetype : undefined) ||
      detectMediaType(file.buffer);
    return { buf: file.buffer, media };
  }
  // raw image body
  if (Buffer.isBuffer(req.body) && req.body.length) {
    const ct = req.headers["content-type"] || "";
    const media = ct.startsWith("image/") ? ct.split(";")[0] : detectMediaType(req.body);
    return { buf: req.body, media };
  }
  // JSON { image: base64 } (with or without data: URI prefix)
  if (req.body && typeof req.body === "object" && typeof (req.body as any).image === "string") {
    let b64 = (req.body as any).image as string;
    const m = b64.match(/^data:(image\/[a-z+]+);base64,(.*)$/i);
    let media = "";
    if (m) {
      media = m[1];
      b64 = m[2];
    }
    const buf = Buffer.from(b64, "base64");
    if (buf.length) return { buf, media: media || detectMediaType(buf) };
  }
  return null;
}

// Field names we accept OCR'd/pasted bill text under (people name the field
// differently — text / screenshot / content / ocr all work).
const TEXT_KEYS = ["text", "screenshot", "content", "ocr", "message"];

/** Pull bill TEXT out of whichever way the client sent it (form field, JSON, or text body). */
function extractText(req: Request): string | null {
  const body = req.body as any;
  // multipart form field or JSON: any of the accepted keys with a string value
  if (body && typeof body === "object") {
    for (const k of TEXT_KEYS) {
      if (typeof body[k] === "string" && body[k].trim()) return body[k].trim();
    }
  }
  // raw text/plain body
  if (typeof body === "string" && body.trim()) return body.trim();
  return null;
}

// --- API ---------------------------------------------------------------

// Analyze a screenshot OR text and record the bill.
app.post("/api/bills/analyze", upload.any(), async (req: Request, res: Response) => {
  try {
    const img = extractImage(req);
    const text = img ? null : extractText(req);
    console.log(
      `[analyze] Content-Type=${req.headers["content-type"] || "-"} ` +
        `图片=${img ? img.buf.length + "字节" : "无"} 文字=${text ? text.length + "字" : "无"} ` +
        `来源=${(req.query.source as string) || "-"}`,
    );
    dbg("请求体字段:", req.body && typeof req.body === "object" ? Object.keys(req.body) : typeof req.body);
    if (text) dbg("提取到的文字全文:", text);
    if (!img && !text) {
      console.log("[analyze] 拒绝：既没有图片也没有文字");
      return res.status(400).json({
        error: "没有收到内容。请上传截图（表单文件 / 原始图片 / JSON base64），或提交文字（表单字段 text / JSON {text} / text 正文）。",
      });
    }
    if (!hasCredentials()) {
      return res.status(503).json({ error: `${credentialHint()}请设置后重试。` });
    }

    const source = (req.query.source as string) || (req.body?.source as string) || "api";
    const analysis = img ? await analyzeBill(img.buf, img.media as any) : await analyzeBillText(text!);
    console.log(
      `[analyze] 识别完成：商家=${analysis.merchant ?? "无"} 金额=${analysis.total ?? "无"} ` +
        `类别=${analysis.category} 把握=${analysis.confidence}`,
    );

    const id = crypto.randomUUID();
    const imageUrl = img ? saveImage(img.buf, img.media, id) : undefined;
    const bill: Bill = {
      id,
      status: "pending", // draft — user confirms before it counts
      createdAt: new Date().toISOString(),
      source,
      imageUrl,
      ...analysis,
    };
    addBill(bill);

    // The Shortcut opens this to let the user review & confirm the order.
    const confirmUrl = `${req.protocol}://${req.get("host")}/confirm.html?id=${id}`;
    const amount = analysis.total != null ? `${analysis.currency || ""}${analysis.total}` : "未识别金额";
    console.log(`[analyze] 已存草稿 id=${id} confirmUrl=${confirmUrl}`);
    res.json({
      ok: true,
      summary: `识别到：${analysis.merchant || "未知商家"} ${amount}（${analysis.category}），点开确认`,
      confirmUrl,
      bill,
    });
  } catch (err: any) {
    console.error("[analyze] 失败:", err?.status || "", err?.message || err);
    dbg("错误详情:", err?.stack || err);
    const status = err?.status && Number.isInteger(err.status) ? err.status : 500;
    res.status(status).json({ error: err?.message || "分析失败" });
  }
});

// Friendly guard: people often point the iOS "Open URL" (a GET) at the analyze
// endpoint. Without this it would fall through to GET /api/bills/:id (id="analyze")
// and return a confusing "未找到". Explain what to do instead.
app.get("/api/bills/analyze", (_req, res) => {
  res.status(405).json({
    error:
      "这个接口只接受 POST 上传截图，不能用浏览器/「打开 URL」直接访问。" +
      "在快捷指令里请用「获取 URL 内容 / Get Contents of URL」：方法 POST，请求体 选 表单，" +
      "加一个 文件 字段（名称 screenshot，值为「屏幕快照」），成功后再「打开 URL」跳转到返回的 confirmUrl。",
  });
});

// List bills. Defaults to confirmed; ?status=pending|confirmed|all to filter.
app.get("/api/bills", (req, res) => {
  const status = (req.query.status as string) || "confirmed";
  const all = listBills();
  const bills = status === "all" ? all : all.filter((b) => b.status === status);
  res.json({ bills, pendingCount: all.filter((b) => b.status === "pending").length });
});

app.get("/api/bills/:id", (req, res) => {
  const bill = getBill(req.params.id);
  if (!bill) return res.status(404).json({ error: "未找到" });
  res.json({ bill });
});

const EDITABLE = ["merchant", "total", "currency", "date", "category", "paymentMethod", "note"];

function pickEdits(body: any): Partial<Bill> {
  const patch: Record<string, unknown> = {};
  for (const k of EDITABLE) if (k in (body || {})) patch[k] = body[k];
  if (typeof patch.total === "string") {
    const n = parseFloat((patch.total as string).replace(/[^0-9.\-]/g, ""));
    patch.total = Number.isFinite(n) ? n : null;
  }
  return patch as Partial<Bill>;
}

// Manual correction of extracted fields (does not change status).
app.patch("/api/bills/:id", (req, res) => {
  const updated = updateBill(req.params.id, pickEdits(req.body));
  if (!updated) return res.status(404).json({ error: "未找到" });
  res.json({ bill: updated });
});

// Confirm a draft: apply any last edits and mark it confirmed (counts in stats).
app.post("/api/bills/:id/confirm", (req, res) => {
  const patch = pickEdits(req.body);
  const updated = updateBill(req.params.id, {
    ...patch,
    status: "confirmed",
    confirmedAt: new Date().toISOString(),
  });
  if (!updated) return res.status(404).json({ error: "未找到" });
  res.json({ ok: true, bill: updated });
});

app.delete("/api/bills/:id", (req, res) => {
  res.json({ ok: deleteBill(req.params.id) });
});

// Aggregate stats for the dashboard (confirmed bills only).
app.get("/api/stats", (_req, res) => {
  const bills = listBills().filter((b) => b.status === "confirmed");
  const byCategory: Record<string, number> = {};
  const byMonth: Record<string, number> = {};
  let total = 0;
  for (const b of bills) {
    const amt = typeof b.total === "number" ? b.total : 0;
    total += amt;
    byCategory[b.category] = (byCategory[b.category] || 0) + amt;
    const month = (b.date || b.createdAt).slice(0, 7);
    byMonth[month] = (byMonth[month] || 0) + amt;
  }
  res.json({ count: bills.length, total, byCategory, byMonth });
});

// --- Static ------------------------------------------------------------
app.use("/images", express.static(IMAGE_DIR));
app.use(express.static(PUBLIC_DIR));

app.listen(PORT, HOST, () => {
  const provider =
    process.env.BILL_PROVIDER === "openai" ? "OpenAI 兼容"
    : process.env.BILL_PROVIDER === "mock" ? "Mock 离线演示"
    : "Anthropic (Claude)";
  const model =
    process.env.BILL_PROVIDER === "openai" ? process.env.LLM_MODEL || "(未设置 LLM_MODEL)"
    : process.env.BILL_PROVIDER === "mock" ? "内置示例数据"
    : process.env.BILL_MODEL || "claude-opus-5";
  const ips = lanAddresses();
  console.log(`\n  账单助手已启动`);
  console.log(`  本机访问:      http://localhost:${PORT}`);
  if (ips.length) {
    console.log(`  手机访问(同一 Wi-Fi):`);
    for (const ip of ips) console.log(`                 http://${ip}:${PORT}`);
    console.log(`  快捷指令里填:  POST http://${ips[0]}:${PORT}/api/bills/analyze?source=backtap`);
  } else {
    console.log(`  (未检测到局域网 IP，请确认已连上 Wi-Fi)`);
  }
  console.log(`  视觉供应商:    ${provider} · 模型 ${model}`);
  console.log(`  凭证状态:      ${hasCredentials() ? "已配置" : "未配置（分析接口会返回 503）"}\n`);
});
