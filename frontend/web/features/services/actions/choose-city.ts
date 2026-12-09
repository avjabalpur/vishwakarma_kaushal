"use server";

import { cookies } from "next/headers";
import { getCurrentUser } from "@/features/auth/server";
import { getRegions } from "@/features/catalog/server";
import { getServerApi } from "@/services/api/server-client";
import { CITY_COOKIE, CITY_COOKIE_DAYS } from "../types/city";

/**
 * Remembers the city chosen on the services pages: in a cookie for everyone, and as the signed-in user's own city
 * (so it is the default on every device). Ignores anything that is not a live city.
 */
export async function chooseCity(regionId: string): Promise<void> {
  const cities = await getRegions("customers");
  if (!cities.some((r) => r.kind === "city" && r.id === regionId)) return;

  (await cookies()).set(CITY_COOKIE, regionId, {
    maxAge: CITY_COOKIE_DAYS * 24 * 60 * 60,
    httpOnly: true,
    sameSite: "lax",
    secure: process.env.NODE_ENV === "production",
    path: "/",
  });

  if (await getCurrentUser()) {
    try {
      await (await getServerApi()).PUT("/api/v1/me/home-city", { body: { regionId } });
    } catch {
      // The cookie still applies; saving to the account is a convenience.
    }
  }
}
