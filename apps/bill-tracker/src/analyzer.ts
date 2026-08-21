// Bill screenshot -> structured data, using Claude vision.
import Anthropic from "@anthropic-ai/sdk";
import { CATEGORIES, type BillAnalysis } from "./types.js";

// Default to the most capable model; override with BILL_MODEL if desired.
const MODEL = process.env.BILL_MODEL || "claude-opus-5";

type MediaType = Anthropic.Base64ImageSource["media_type"];

const SUPPORTED_MEDIA: Record<string, MediaType> = {
  png: "image/png",
  jpg: "image/jpeg",
  jpeg: "image/jpeg",
  gif: "image/gif",
  webp: "image/webp",
};

/** Detect image media type from the raw bytes (magic numbers). Falls back to png. */
export function detectMediaType(buf: Buffer): MediaType {
  if (buf.length >= 3 && buf[0] === 0xff && buf[1] === 0xd8 && buf[2] === 0xff) return "image/jpeg";
  if (buf.length >= 8 && buf[0] === 0x89 && buf[1] === 0x50 && buf[2] === 0x4e && buf[3] === 0x47)
    return "image/png";
  if (buf.length >= 4 && buf[0] === 0x47 && buf[1] === 0x49 && buf[2] === 0x46) return "image/gif";
  if (
    buf.length >= 12 &&
    buf.toString("ascii", 0, 4) === "RIFF" &&
    buf.toString("ascii", 8, 12) === "WEBP"
  )
    return "image/webp";
  return "image/png";
}

export function mediaTypeFromExt(ext: string): MediaType | null {
  return SUPPORTED_MEDIA[ext.toLowerCase().replace(/^\./, "")] ?? null;
}

const SYSTEM_PROMPT = `你是一个账单/小票识别助手。用户会给你一张手机截图，通常是支付成功页面、外卖/购物订单、银行短信、收据或小票。
请仔细阅读图中的文字，提取这笔消费的关键信息，并只输出一个 JSON 对象，不要输出任何解释文字、不要用 markdown 代码块。

JSON 字段：
- merchant: 商家/收款方名称（字符串，找不到用 null）
- total: 这笔账单的总金额，纯数字，不带货币符号（数字，找不到用 null）
- currency: 货币，用 ISO 代码，如 "CNY" "USD" "EUR"（找不到时若是人民币符号 ¥/￥ 用 "CNY"，否则 null）
- date: 交易日期，格式 YYYY-MM-DD（图中没有日期就用 null）
- category: 消费类别，必须从这个列表里选一个最贴切的：${CATEGORIES.join("、")}
- paymentMethod: 支付方式，如 "微信支付" "支付宝" "信用卡" "Apple Pay"（找不到用 null）
- items: 明细数组，每项 {name, quantity, amount}；没有明细就用空数组 []
- note: 一句话备注，任何值得记录的补充信息（可为 null）
- confidence: 0 到 1 之间的数字，表示这张截图确实是一笔账单/消费记录的把握程度。如果截图明显不是账单（比如聊天、桌面、网页），给一个低于 0.4 的值。

金额一律用消费金额（实付/合计），不要用余额或积分。只返回 JSON。`;

let client: Anthropic | null = null;
function getClient(): Anthropic {
  if (!client) client = new Anthropic();
  return client;
}

/** Pull the first balanced JSON object out of a model response. */
export function extractJson(text: string): unknown {
  const fenced = text.match(/```(?:json)?\s*([\s\S]*?)```/i);
  const candidate = fenced ? fenced[1] : text;
  const start = candidate.indexOf("{");
  if (start === -1) throw new Error("模型未返回 JSON");
  let depth = 0;
  for (let i = start; i < candidate.length; i++) {
    const ch = candidate[i];
    if (ch === "{") depth++;
    else if (ch === "}") {
      depth--;
      if (depth === 0) return JSON.parse(candidate.slice(start, i + 1));
    }
  }
  throw new Error("模型返回的 JSON 不完整");
}

export function coerce(raw: any): BillAnalysis {
  const num = (v: unknown): number | null => {
    if (typeof v === "number" && Number.isFinite(v)) return v;
    if (typeof v === "string") {
      const n = parseFloat(v.replace(/[^0-9.\-]/g, ""));
      return Number.isFinite(n) ? n : null;
    }
    return null;
  };
  const str = (v: unknown): string | null =>
    typeof v === "string" && v.trim() ? v.trim() : null;

  const category =
    typeof raw?.category === "string" && (CATEGORIES as readonly string[]).includes(raw.category)
      ? raw.category
      : "其他";

  const items = Array.isArray(raw?.items)
    ? raw.items
        .filter((it: any) => it && (it.name || it.amount != null))
        .map((it: any) => ({
          name: str(it.name) ?? "商品",
          quantity: num(it.quantity) ?? undefined,
          amount: num(it.amount) ?? undefined,
        }))
    : [];

  let confidence = num(raw?.confidence);
  if (confidence == null) confidence = 0.5;
  confidence = Math.max(0, Math.min(1, confidence));

  return {
    merchant: str(raw?.merchant),
    total: num(raw?.total),
    currency: str(raw?.currency),
    date: str(raw?.date),
    category,
    paymentMethod: str(raw?.paymentMethod),
    items,
    note: str(raw?.note),
    confidence,
  };
}

/** Analyze a screenshot buffer and return structured bill data. */
export async function analyzeBill(
  image: Buffer,
  mediaType?: MediaType,
): Promise<BillAnalysis> {
  const media = mediaType ?? detectMediaType(image);
  const response = await getClient().messages.create({
    model: MODEL,
    max_tokens: 2048,
    system: SYSTEM_PROMPT,
    messages: [
      {
        role: "user",
        content: [
          {
            type: "image",
            source: { type: "base64", media_type: media, data: image.toString("base64") },
          },
          { type: "text", text: "识别这张截图里的账单信息，按要求只返回 JSON。" },
        ],
      },
    ],
  });

  const text = response.content
    .filter((b): b is Anthropic.TextBlock => b.type === "text")
    .map((b) => b.text)
    .join("\n");

  return coerce(extractJson(text));
}
