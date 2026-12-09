import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { Address } from "../types/address";

/** The signed-in user's saved addresses (default first); null when signed out or the API is unavailable. */
export async function getAddresses(): Promise<Address[] | null> {
  try {
    const { data } = await (await getServerApi()).GET("/api/v1/me/addresses");
    return data ?? null;
  } catch {
    return null;
  }
}
