import { refreshCatalog } from "@/features/catalog/actions";

/** After a successful change, clears the website's cached services and city lists so the change shows at once. */
export async function withCatalogRefresh<T extends { error?: unknown }>(call: Promise<T>): Promise<T> {
  const result = await call;
  if (result.error === undefined) await refreshCatalog();
  return result;
}
