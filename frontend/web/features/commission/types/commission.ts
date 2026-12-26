import type { components } from "@/services/api/schema";

type Schemas = components["schemas"];
export type CommissionSummary = Schemas["ProviderCommissionSummary"];
export type CommissionRule = Schemas["CommissionRule"];
export type LedgerEntry = Schemas["LedgerEntry"];
export type BookingPlatformFee = Schemas["BookingPlatformFee"];
export type CommissionBalanceItem = Schemas["CommissionBalanceItem"];
export type CommissionTotals = Schemas["CommissionTotals"];
export type CommissionMonth = Schemas["CommissionMonth"];
export type AdminProviderCommission = Schemas["AdminProviderCommission"];

export type Paged<T> = { items: T[]; page: number; pageSize: number; totalCount: number };

/** Ledger entry kinds, as the API sends them. */
export const LEDGER_KINDS = [
  "commission",
  "offer_credit",
  "referral_credit",
  "payment",
  "payout",
  "waiver",
  "adjustment",
  "reversal",
] as const;
export type LedgerKind = (typeof LEDGER_KINDS)[number];

export const LEDGER_METHODS = ["cash", "upi", "bank_transfer", "other"] as const;
export type LedgerMethod = (typeof LEDGER_METHODS)[number];

/** Filters of the admin balance list. */
export const BALANCE_FILTERS = ["owed", "overdue", "blocked", "credit"] as const;
export type BalanceFilter = (typeof BALANCE_FILTERS)[number];

export const toLedgerKind = (kind: string): LedgerKind =>
  (LEDGER_KINDS as readonly string[]).includes(kind) ? (kind as LedgerKind) : "adjustment";

export const toLedgerMethod = (method: string | null): LedgerMethod =>
  method && (LEDGER_METHODS as readonly string[]).includes(method) ? (method as LedgerMethod) : "other";

export const isBalanceFilter = (value: unknown): value is BalanceFilter =>
  typeof value === "string" && (BALANCE_FILTERS as readonly string[]).includes(value);

/** A rate in basis points as a percentage text: 500 → "5", 450 → "4.5". */
export const ratePercent = (bps: number | string) => String(Number(bps) / 100);
