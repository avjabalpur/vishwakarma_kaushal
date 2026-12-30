import "server-only";
import { connection } from "next/server";
import { publicApi } from "@/services/api/public-client";
import type { FeaturedProvider } from "../types/provider-search";

/** Professionals for the home page; empty when there are none or the API is unavailable. Not cached, like search. */
export async function getFeaturedProviders(): Promise<FeaturedProvider[]> {
  // Request-time data: never part of a prerender.
  await connection();
  try {
    const { data } = await publicApi.GET("/api/v1/providers/featured", { cache: "no-store" });
    return data ?? [];
  } catch {
    return [];
  }
}
