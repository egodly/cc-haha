// Tiny JSON-file backed store. No native deps so the app runs anywhere Node runs.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import type { Bill } from "./types.js";

const here = path.dirname(fileURLToPath(import.meta.url));
const DATA_DIR = path.resolve(here, "..", "data");
const DB_FILE = path.join(DATA_DIR, "bills.json");
export const IMAGE_DIR = path.join(DATA_DIR, "images");

function ensureDirs(): void {
  fs.mkdirSync(DATA_DIR, { recursive: true });
  fs.mkdirSync(IMAGE_DIR, { recursive: true });
}

function readAll(): Bill[] {
  ensureDirs();
  if (!fs.existsSync(DB_FILE)) return [];
  try {
    const raw = fs.readFileSync(DB_FILE, "utf8").trim();
    if (!raw) return [];
    const parsed = JSON.parse(raw);
    return Array.isArray(parsed) ? (parsed as Bill[]) : [];
  } catch {
    // Corrupt file shouldn't crash the server; start fresh but keep a backup.
    try {
      fs.copyFileSync(DB_FILE, `${DB_FILE}.corrupt-${Date.now()}`);
    } catch {
      /* ignore */
    }
    return [];
  }
}

function writeAll(bills: Bill[]): void {
  ensureDirs();
  const tmp = `${DB_FILE}.tmp`;
  fs.writeFileSync(tmp, JSON.stringify(bills, null, 2));
  fs.renameSync(tmp, DB_FILE); // atomic-ish replace
}

export function listBills(): Bill[] {
  // Newest first.
  return readAll().sort((a, b) => b.createdAt.localeCompare(a.createdAt));
}

export function addBill(bill: Bill): Bill {
  const bills = readAll();
  bills.push(bill);
  writeAll(bills);
  return bill;
}

export function getBill(id: string): Bill | undefined {
  return readAll().find((b) => b.id === id);
}

export function updateBill(id: string, patch: Partial<Bill>): Bill | undefined {
  const bills = readAll();
  const idx = bills.findIndex((b) => b.id === id);
  if (idx === -1) return undefined;
  bills[idx] = { ...bills[idx], ...patch, id };
  writeAll(bills);
  return bills[idx];
}

export function deleteBill(id: string): boolean {
  const bills = readAll();
  const next = bills.filter((b) => b.id !== id);
  if (next.length === bills.length) return false;
  writeAll(next);
  // Best-effort delete of the stored image.
  const removed = bills.find((b) => b.id === id);
  if (removed?.imageUrl) {
    const file = path.join(IMAGE_DIR, path.basename(removed.imageUrl));
    fs.rm(file, () => {});
  }
  return true;
}
