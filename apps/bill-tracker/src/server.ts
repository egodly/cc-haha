// Bill Tracker server: receives screenshots, analyzes them with Claude, records bills.
import express, { type Request, type Response } from "express";
import multer from "multer";
import fs from "node:fs";
import path from "node:path";
import crypto from "node:crypto";
import { fileURLToPath } from "node:url";
import { analyzeBill, detectMediaType, mediaTypeFromExt } from "./analyzer.js";
import { addBill, deleteBill, getBill, listBills, updateBill, IMAGE_DIR } from "./store.js";
import type { Bill } from "./types.js";

const here = path.dirname(fileURLToPath(import.meta.url));
const PUBLIC_DIR = path.resolve(here, "..", "public");
const PORT = Number(process.env.PORT || 3000);
const MAX_BYTES = 15 * 1024 * 1024; // 15MB, matches Claude's request cap headroom

const app = express();
const upload = multer({ storage: multer.memoryStorage(), limits: { fileSize: MAX_BYTES } });

// Raw image bodies (Shortcuts "Get Contents of URL" can POST the screenshot directly).
app.use(express.raw({ type: ["image/*", "application/octet-stream"], limit: MAX_BYTES }));
app.use(express.json({ limit: MAX_BYTES }));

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

// --- API ---------------------------------------------------------------

// Analyze a screenshot and record the bill.
app.post("/api/bills/analyze", upload.any(), async (req: Request, res: Response) => {
  try {
    const img = extractImage(req);
    if (!img) {
      return res.status(400).json({ error: "没有收到图片。请通过表单文件、原始图片正文或 JSON base64 上传。" });
    }
    if (!process.env.ANTHROPIC_API_KEY && !process.env.ANTHROPIC_AUTH_TOKEN) {
      return res
        .status(503)
        .json({ error: "服务器未配置 ANTHROPIC_API_KEY，无法调用视觉模型。请设置后重试。" });
    }

    const source = (req.query.source as string) || (req.body?.source as string) || "api";
    const analysis = await analyzeBill(img.buf, img.media as any);

    const id = crypto.randomUUID();
    const imageUrl = saveImage(img.buf, img.media, id);
    const bill: Bill = {
      id,
      createdAt: new Date().toISOString(),
      source,
      imageUrl,
      ...analysis,
    };
    addBill(bill);

    // Shortcuts shows the JSON; give it a friendly summary field too.
    const amount = analysis.total != null ? `${analysis.currency || ""}${analysis.total}` : "未识别金额";
    res.json({
      ok: true,
      summary: `已记录：${analysis.merchant || "未知商家"} ${amount}（${analysis.category}）`,
      bill,
    });
  } catch (err: any) {
    console.error("analyze failed:", err?.message || err);
    const status = err?.status && Number.isInteger(err.status) ? err.status : 500;
    res.status(status).json({ error: err?.message || "分析失败" });
  }
});

app.get("/api/bills", (_req, res) => {
  res.json({ bills: listBills() });
});

app.get("/api/bills/:id", (req, res) => {
  const bill = getBill(req.params.id);
  if (!bill) return res.status(404).json({ error: "未找到" });
  res.json({ bill });
});

// Manual correction of extracted fields.
app.patch("/api/bills/:id", (req, res) => {
  const allowed = ["merchant", "total", "currency", "date", "category", "paymentMethod", "note"];
  const patch: Record<string, unknown> = {};
  for (const k of allowed) if (k in (req.body || {})) patch[k] = (req.body as any)[k];
  const updated = updateBill(req.params.id, patch as Partial<Bill>);
  if (!updated) return res.status(404).json({ error: "未找到" });
  res.json({ bill: updated });
});

app.delete("/api/bills/:id", (req, res) => {
  res.json({ ok: deleteBill(req.params.id) });
});

// Aggregate stats for the dashboard.
app.get("/api/stats", (_req, res) => {
  const bills = listBills();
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

app.listen(PORT, () => {
  const keyed = !!(process.env.ANTHROPIC_API_KEY || process.env.ANTHROPIC_AUTH_TOKEN);
  console.log(`\n  账单助手已启动  http://localhost:${PORT}`);
  console.log(`  视觉模型密钥: ${keyed ? "已配置" : "未配置（分析接口会返回 503）"}`);
  console.log(`  截图上报接口:  POST http://<你的IP>:${PORT}/api/bills/analyze?source=backtap\n`);
});
