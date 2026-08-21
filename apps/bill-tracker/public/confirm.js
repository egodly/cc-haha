// Bill confirmation screen: review AI-extracted fields, edit, then save.
const CATEGORIES = [
  "餐饮", "购物", "交通", "住房", "娱乐", "医疗",
  "教育", "旅行", "话费网络", "转账", "其他",
];
const CURRENCIES = ["CNY", "USD", "EUR", "GBP", "JPY", "HKD"];

const $ = (id) => document.getElementById(id);
const params = new URLSearchParams(location.search);
const id = params.get("id");

function toast(msg, isErr = false) {
  const el = $("toast");
  el.textContent = msg;
  el.className = "toast show" + (isErr ? " err" : "");
  clearTimeout(toast._t);
  toast._t = setTimeout(() => (el.className = "toast"), 3000);
}

function esc(s) {
  return String(s ?? "").replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c])
  );
}

async function init() {
  if (!id) {
    $("root").innerHTML = `<div class="empty">缺少账单 ID</div>`;
    return;
  }
  let bill;
  try {
    const res = await fetch(`/api/bills/${id}`);
    if (!res.ok) throw new Error("未找到这条账单");
    bill = (await res.json()).bill;
  } catch (err) {
    $("root").innerHTML = `<div class="empty">${esc(err.message)}</div>`;
    return;
  }
  if (bill.status === "confirmed") {
    renderDone(bill, true);
    return;
  }
  renderForm(bill);
}

function renderForm(bill) {
  const lowConf = bill.confidence < 0.4;
  const opt = (v, sel) => `<option value="${esc(v)}" ${v === sel ? "selected" : ""}>${esc(v)}</option>`;
  const items = (bill.items || [])
    .map((it) => `<div><span>${esc(it.name)}${it.quantity ? " ×" + it.quantity : ""}</span><span>${it.amount != null ? it.amount : ""}</span></div>`)
    .join("");

  $("root").innerHTML = `
    ${bill.imageUrl ? `<img class="shot" src="${esc(bill.imageUrl)}" alt="截图" />` : ""}
    ${lowConf ? `<div class="warn">⚠️ 这张截图可能不是账单，或识别把握较低，请仔细核对。</div>` : ""}
    <div class="form">
      <div class="field">
        <label>商家 / 收款方</label>
        <input id="merchant" value="${esc(bill.merchant || "")}" placeholder="例如 瑞幸咖啡" />
      </div>
      <div class="row2">
        <div class="field">
          <label>金额</label>
          <input id="total" type="text" inputmode="decimal" value="${bill.total ?? ""}" placeholder="0.00" />
        </div>
        <div class="field">
          <label>货币</label>
          <select id="currency">${CURRENCIES.map((c) => opt(c, bill.currency || "CNY")).join("")}</select>
        </div>
      </div>
      <div class="row2">
        <div class="field">
          <label>类别</label>
          <select id="category">${CATEGORIES.map((c) => opt(c, bill.category)).join("")}</select>
        </div>
        <div class="field">
          <label>日期</label>
          <input id="date" type="date" value="${esc((bill.date || bill.createdAt || "").slice(0, 10))}" />
        </div>
      </div>
      <div class="field">
        <label>支付方式</label>
        <input id="paymentMethod" value="${esc(bill.paymentMethod || "")}" placeholder="微信支付 / 支付宝 / 信用卡…" />
      </div>
      <div class="field">
        <label>备注</label>
        <textarea id="note" rows="2" placeholder="可选">${esc(bill.note || "")}</textarea>
      </div>
      ${items ? `<div class="field"><label>识别到的明细</label><div class="items">${items}</div></div>` : ""}
      <div class="actions">
        <button class="btn ghost" id="discard">删除</button>
        <button class="btn primary" id="save">确认保存</button>
      </div>
    </div>`;

  $("save").addEventListener("click", save);
  $("discard").addEventListener("click", discard);
}

function collect() {
  return {
    merchant: $("merchant").value.trim() || null,
    total: $("total").value.trim(),
    currency: $("currency").value,
    category: $("category").value,
    date: $("date").value || null,
    paymentMethod: $("paymentMethod").value.trim() || null,
    note: $("note").value.trim() || null,
  };
}

async function save() {
  const btn = $("save");
  btn.disabled = true;
  btn.textContent = "保存中…";
  try {
    const res = await fetch(`/api/bills/${id}/confirm`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(collect()),
    });
    const data = await res.json();
    if (!res.ok) throw new Error(data.error || "保存失败");
    renderDone(data.bill, false);
  } catch (err) {
    toast(err.message, true);
    btn.disabled = false;
    btn.textContent = "确认保存";
  }
}

async function discard() {
  if (!confirm("删除这条草稿？")) return;
  await fetch(`/api/bills/${id}`, { method: "DELETE" });
  $("root").innerHTML = `<div class="done"><div class="big">🗑️</div><p>已删除</p><p><a class="help" href="/">查看账单列表 →</a></p></div>`;
}

function renderDone(bill, already) {
  const sym = { CNY: "¥", USD: "$", EUR: "€", GBP: "£", JPY: "¥", HKD: "HK$" }[bill.currency] || "";
  const amt = bill.total != null ? `${sym}${bill.total}` : "";
  $("root").innerHTML = `
    <div class="done">
      <div class="big">🎉</div>
      <p style="color:var(--text);font-size:17px;font-weight:600;margin:8px 0 2px">${already ? "这条已确认" : "已记入账单"}</p>
      <p>${esc(bill.merchant || "未知商家")} · ${esc(bill.category)} · ${amt}</p>
      <p style="margin-top:18px"><a class="help" href="/">查看账单列表 →</a></p>
    </div>`;
}

init();

if ("serviceWorker" in navigator) {
  navigator.serviceWorker.register("/sw.js").catch(() => {});
}
