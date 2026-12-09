import "server-only";
import { publicApi } from "@/services/api/public-client";
import type { BookableService } from "../types/booking";

/** A professional's service with its price, while it can be booked; null otherwise. */
export async function getBookableService(providerServiceId: string): Promise<BookableService | null> {
  try {
    const { data } = await publicApi.GET("/api/v1/provider-services/{id}", {
      params: { path: { id: providerServiceId } },
      cache: "no-store",
    });
    return data ?? null;
  } catch {
    return null;
  }
}
