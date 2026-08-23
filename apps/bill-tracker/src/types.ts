// Shared types for the bill tracker.

/** A single line item on a bill (optional detail extracted from the image). */
export interface BillItem {
  name: string;
  quantity?: number;
  amount?: number;
}

/** Structured data extracted from a bill/receipt screenshot by Claude vision. */
export interface BillAnalysis {
  merchant: string | null;
  /** Total amount charged, as a number (no currency symbol). */
  total: number | null;
  currency: string | null;
  /** ISO date (YYYY-MM-DD) if the bill shows one, else null. */
  date: string | null;
  /** One of the categories in CATEGORIES, best guess. */
  category: string;
  paymentMethod: string | null;
  items: BillItem[];
  /** Free-form note / anything notable Claude wants to surface. */
  note: string | null;
  /** Model confidence 0-1 that this screenshot actually was a bill. */
  confidence: number;
}

/**
 * Lifecycle of a record:
 * - "pending": analyzed but not yet confirmed by the user (a draft order).
 * - "confirmed": user reviewed and saved it; counts toward totals/stats.
 */
export type BillStatus = "pending" | "confirmed";

/** A persisted bill record. */
export interface Bill extends BillAnalysis {
  id: string;
  status: BillStatus;
  /** When the record was created (ISO timestamp). */
  createdAt: string;
  /** When the user confirmed it (ISO timestamp), if confirmed. */
  confirmedAt?: string;
  /** How the screenshot arrived: "backtap" | "upload" | "api". */
  source: string;
  /** Relative URL to the stored screenshot thumbnail, if kept. */
  imageUrl?: string;
}

export const CATEGORIES = [
  "餐饮",
  "购物",
  "交通",
  "住房",
  "娱乐",
  "医疗",
  "教育",
  "旅行",
  "话费网络",
  "转账",
  "其他",
] as const;

export type Category = (typeof CATEGORIES)[number];
