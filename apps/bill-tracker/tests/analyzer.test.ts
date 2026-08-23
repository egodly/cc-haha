import { test } from "node:test";
import assert from "node:assert/strict";
import {
  extractJson,
  coerce,
  detectMediaType,
  mediaTypeFromExt,
} from "../src/analyzer.js";

test("extractJson: plain JSON object", () => {
  assert.deepEqual(extractJson('{"total": 42}'), { total: 42 });
});

test("extractJson: strips ```json fences", () => {
  const text = "```json\n{\"merchant\": \"星巴克\"}\n```";
  assert.deepEqual(extractJson(text), { merchant: "星巴克" });
});

test("extractJson: ignores prose around the object", () => {
  const text = '好的，识别结果如下：{"total": 9.9, "note": "含 {嵌套} 括号"} 以上。';
  assert.deepEqual(extractJson(text), { total: 9.9, note: "含 {嵌套} 括号" });
});

test("extractJson: handles nested objects (balanced braces)", () => {
  const out = extractJson('{"a": {"b": {"c": 1}}, "d": 2}') as any;
  assert.equal(out.a.b.c, 1);
  assert.equal(out.d, 2);
});

test("extractJson: throws when no JSON present", () => {
  assert.throws(() => extractJson("这不是账单"));
});

test("coerce: normalizes a well-formed payload", () => {
  const b = coerce({
    merchant: "  瑞幸咖啡 ",
    total: "¥19.9",
    currency: "CNY",
    date: "2026-08-21",
    category: "餐饮",
    paymentMethod: "微信支付",
    items: [{ name: "生椰拿铁", quantity: "1", amount: "19.9" }],
    note: null,
    confidence: 0.92,
  });
  assert.equal(b.merchant, "瑞幸咖啡");
  assert.equal(b.total, 19.9);
  assert.equal(b.category, "餐饮");
  assert.equal(b.items.length, 1);
  assert.equal(b.items[0].amount, 19.9);
  assert.equal(b.confidence, 0.92);
});

test("coerce: unknown category falls back to 其他", () => {
  assert.equal(coerce({ category: "外星消费" }).category, "其他");
});

test("coerce: missing category falls back to 其他", () => {
  assert.equal(coerce({}).category, "其他");
});

test("coerce: non-numeric total becomes null", () => {
  assert.equal(coerce({ total: "免费" }).total, null);
});

test("coerce: clamps confidence into [0,1] and defaults to 0.5", () => {
  assert.equal(coerce({ confidence: 5 }).confidence, 1);
  assert.equal(coerce({ confidence: -2 }).confidence, 0);
  assert.equal(coerce({}).confidence, 0.5);
});

test("coerce: drops empty item rows", () => {
  const b = coerce({ items: [{ name: "" }, { name: "水", amount: 2 }, null] });
  assert.equal(b.items.length, 1);
  assert.equal(b.items[0].name, "水");
});

test("coerce: never throws on garbage input", () => {
  assert.doesNotThrow(() => coerce(null));
  assert.doesNotThrow(() => coerce("nonsense"));
  assert.doesNotThrow(() => coerce(42));
});

test("detectMediaType: recognizes magic numbers", () => {
  assert.equal(detectMediaType(Buffer.from([0x89, 0x50, 0x4e, 0x47, 0, 0, 0, 0])), "image/png");
  assert.equal(detectMediaType(Buffer.from([0xff, 0xd8, 0xff, 0xe0])), "image/jpeg");
  assert.equal(detectMediaType(Buffer.from("GIF89a")), "image/gif");
  const webp = Buffer.concat([Buffer.from("RIFF"), Buffer.from([0, 0, 0, 0]), Buffer.from("WEBP")]);
  assert.equal(detectMediaType(webp), "image/webp");
});

test("detectMediaType: unknown bytes fall back to png", () => {
  assert.equal(detectMediaType(Buffer.from([1, 2, 3])), "image/png");
});

test("mediaTypeFromExt: maps extensions, with or without dot", () => {
  assert.equal(mediaTypeFromExt(".JPG"), "image/jpeg");
  assert.equal(mediaTypeFromExt("png"), "image/png");
  assert.equal(mediaTypeFromExt(".webp"), "image/webp");
  assert.equal(mediaTypeFromExt(".heic"), null);
});
