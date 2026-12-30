import "server-only";
import type { ListParams } from "@/lib/list-query";
import { getServerApi } from "@/services/api/server-client";
import type {
  AdminProviderCommission,
  BalanceFilter,
  CommissionBalanceItem,
  CommissionMonth,
  CommissionSummary,
  CommissionTotals,
  LedgerEntry,
  Paged,
} from "../types/commission";

type RawPage<T> = {
  items: T[];
  page: number | string;
  pageSize: number | string;
  totalCount: number | string;
};

const toPage = <T>(data: RawPage<T>): Paged<T> => ({
  items: data.items,
  page: Number(data.page),
  pageSize: Number(data.pageSize),
  totalCount: Number(data.totalCount),
});

/** Runs an API read; null when signed out, without permission or when the API is unavailable. */
async function read<T>(call: () => Promise<{ data?: T }>): Promise<T | null> {
  try {
    return (await call()).data ?? null;
  } catch {
    return null;
  }
}

/** The signed-in professional's balance, due date, block and rule. */
export async function getMyCommission(): Promise<CommissionSummary | null> {
  const api = await getServerApi();
  return read(() => api.GET("/api/v1/me/provider/commission"));
}

/** The signed-in professional's ledger, newest first. */
export async function getMyLedger(list: ListParams = {}, page?: number): Promise<Paged<LedgerEntry> | null> {
  const api = await getServerApi();
  const data = await read(() =>
    api.GET("/api/v1/me/provider/commission/entries", { params: { query: { ...list, page } } }),
  );
  return data ? toPage(data) : null;
}

export type BalanceFilters = ListParams & { filter?: BalanceFilter };

/** Professionals with a balance or a block, for admins. */
export async function getCommissionBalances(
  filters: BalanceFilters,
  page?: number,
): Promise<Paged<CommissionBalanceItem> | null> {
  const api = await getServerApi();
  const data = await read(() =>
    api.GET("/api/v1/admin/commission", { params: { query: { ...filters, page } } }),
  );
  return data ? toPage(data) : null;
}

export async function getCommissionTotals(): Promise<CommissionTotals | null> {
  const api = await getServerApi();
  return read(() => api.GET("/api/v1/admin/commission/totals"));
}

export async function getCommissionMonths(): Promise<CommissionMonth[] | null> {
  const api = await getServerApi();
  return read(() => api.GET("/api/v1/admin/commission/months", { params: { query: { months: 6 } } }));
}

export async function getAdminProviderCommission(
  providerId: string,
): Promise<AdminProviderCommission | null> {
  const api = await getServerApi();
  return read(() =>
    api.GET("/api/v1/admin/providers/{id}/commission", { params: { path: { id: providerId } } }),
  );
}

export async function getAdminLedger(
  providerId: string,
  list: ListParams = {},
  page?: number,
): Promise<Paged<LedgerEntry> | null> {
  const api = await getServerApi();
  const data = await read(() =>
    api.GET("/api/v1/admin/providers/{id}/commission/entries", {
      params: { path: { id: providerId }, query: { ...list, page } },
    }),
  );
  return data ? toPage(data) : null;
}
