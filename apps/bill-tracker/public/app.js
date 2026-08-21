// Front-end for the bill tracker.
const CATEGORY_ICONS = {
  餐饮: "🍜", 购物: "🛍️", 交通: "🚕", 住房: "🏠", 娱乐: "🎮",
  医疗: "💊", 教育: "📚", 旅行: "✈️", 话费网络: "📶", 转账: "💸", 其他: "🧾",
};

let allBills = [];
let activeCat = "全部";

const $ = (id) => document.getElementById(id);

function toast(msg, isErr = false) {
  const el = $("toast");
  el.textContent = msg;
  el.className = "toast show" + (isErr ? " err" : "");
  clearTimeout(toast._t);
  toast._t = setTimeout(() => (el.className = "toast"), 3200);
}

function money(n, currency) {
  if (typeof n !== "number") return "—";
  const sym = { CNY: "¥", USD: "$", EUR: "€", GBP: "£", JPY: "¥", HKD: "HK$" }[currency] || (currency ? currency + " " : "");
  return sym + n.toLocaleString("zh-CN", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
}

async function load() {
  const [statsRes, billsRes, pendingRes] = await Promise.all([
    fetch("/api/stats").then((r) => r.json()),
    fetch("/api/bills").then((r) => r.json()),
    fetch("/api/bills?status=pending").then((r) => r.json()),
  ]);
  allBills = billsRes.bills || [];
  renderSummary(statsRes);
  renderPending(pendingRes.bills || []);
  renderChips();
  renderList();
}

function renderPending(pending) {
  const box = $("pending");
  if (!pending.length) {
    box.innerHTML = "";
    return;
  }
  box.innerHTML = pending
    .map((b) => {
      const sym = { CNY: "¥", USD: "$", EUR: "€", GBP: "£", JPY: "¥", HKD: "HK$" }[b.currency] || "";
      const amt = b.total != null ? `${sym}${b.total}` : "待填金额";
      return `<a class="pending-card" href="/confirm.html?id=${b.id}">
        <span class="dot"></span>
        <span class="pc-body"><b>${escapeHtml(b.merchant || "未知商家")}</b><small>${amt} · ${b.category} · 待确认</small></span>
        <span class="pc-go">去确认 ›</span>
      </a>`;
    })
    .join("");
}

function renderSummary(stats) {
  $("total").textContent = money(stats.total || 0, "CNY");
  $("meta").textContent = `共 ${stats.count || 0} 笔记录`;
  const cats = Object.entries(stats.byCategory || {})
    .filter(([, v]) => v > 0)
    .sort((a, b) => b[1] - a[1])
    .slice(0, 6);
  const max = Math.max(1, ...cats.map(([, v]) => v));
  $("bars").innerHTML = cats
    .map(
      ([cat, v]) => `
      <div class="bar-row">
        <span class="cat">${CATEGORY_ICONS[cat] || ""} ${cat}</span>
        <span class="bar-track"><span class="bar-fill" style="width:${(v / max) * 100}%"></span></span>
        <span class="val">${money(v, "CNY")}</span>
      </div>`
    )
    .join("");
}

function renderChips() {
  const cats = ["全部", ...new Set(allBills.map((b) => b.category))];
  $("chips").innerHTML = cats
    .map(
      (c) => `<span class="chip ${c === activeCat ? "active" : ""}" data-cat="${c}">${c}</span>`
    )
    .join("");
  $("chips")
    .querySelectorAll(".chip")
    .forEach((el) =>
      el.addEventListener("click", () => {
        activeCat = el.dataset.cat;
        renderChips();
        renderList();
      })
    );
}

function renderList() {
  const bills = activeCat === "全部" ? allBills : allBills.filter((b) => b.category === activeCat);
  const list = $("list");
  if (!bills.length) {
    list.innerHTML = `<div class="empty">还没有账单记录<br/>试着上传一张截图，或在手机上背面双击 📱</div>`;
    return;
  }
  list.innerHTML = bills
    .map((b) => {
      const thumb = b.imageUrl
        ? `<img src="${b.imageUrl}" alt="" />`
        : CATEGORY_ICONS[b.category] || "🧾";
      const when = (b.date || b.createdAt || "").slice(0, 10);
      const low = b.confidence < 0.4 ? `<span class="low">· 可能不是账单</span>` : "";
      const pay = b.paymentMethod ? `<span class="tag">${b.paymentMethod}</span>` : "";
      return `
      <div class="bill" data-id="${b.id}">
        <div class="thumb">${thumb}</div>
        <div class="body">
          <div class="merchant">${escapeHtml(b.merchant || "未知商家")}</div>
          <div class="sub"><span class="tag">${b.category}</span>${pay}<span>${when}</span></div>
        </div>
        <div class="amt"><div class="num">${money(b.total, b.currency)}</div>${low}</div>
        <button class="del" title="删除">✕</button>
      </div>`;
    })
    .join("");
  list.querySelectorAll(".bill").forEach((el) => {
    el.querySelector(".del").addEventListener("click", (e) => {
      e.stopPropagation();
      del(el.dataset.id);
    });
  });
}

function escapeHtml(s) {
  return String(s).replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

async function del(id) {
  if (!confirm("删除这条账单记录？")) return;
  await fetch(`/api/bills/${id}`, { method: "DELETE" });
  toast("已删除");
  load();
}

async function upload(file) {
  if (!file) return;
  toast("正在识别账单… ", false);
  const fd = new FormData();
  fd.append("screenshot", file);
  try {
    const res = await fetch("/api/bills/analyze?source=upload", { method: "POST", body: fd });
    const data = await res.json();
    if (!res.ok) throw new Error(data.error || "识别失败");
    // Go straight to the confirmation screen to review before saving.
    location.href = `/confirm.html?id=${data.bill.id}`;
  } catch (err) {
    toast(err.message, true);
  }
}

// Drop zone wiring
const drop = $("drop");
const fileInput = $("file");
drop.addEventListener("click", () => fileInput.click());
fileInput.addEventListener("change", () => upload(fileInput.files[0]));
["dragover", "dragenter"].forEach((ev) =>
  drop.addEventListener(ev, (e) => {
    e.preventDefault();
    drop.classList.add("drag");
  })
);
["dragleave", "drop"].forEach((ev) =>
  drop.addEventListener(ev, (e) => {
    e.preventDefault();
    drop.classList.remove("drag");
  })
);
drop.addEventListener("drop", (e) => {
  const f = e.dataTransfer?.files?.[0];
  if (f) upload(f);
});
// Paste a screenshot straight from clipboard.
document.addEventListener("paste", (e) => {
  const item = [...(e.clipboardData?.items || [])].find((i) => i.type.startsWith("image/"));
  if (item) upload(item.getAsFile());
});

load();

if ("serviceWorker" in navigator) {
  navigator.serviceWorker.register("/sw.js").catch(() => {});
}
