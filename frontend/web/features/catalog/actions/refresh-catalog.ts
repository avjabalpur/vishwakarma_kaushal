"use server";

import { updateTag } from "next/cache";
import { getCurrentUser } from "@/features/auth/server";
import { CATALOG_TAG } from "../types/catalog";

/**
 * Clears the cached services and cities after an admin changed them, so the site shows the change immediately.
 * The change itself is made (and authorized) by the API; this only refreshes the web cache.
 */
export async function refreshCatalog(): Promise<void> {
  const user = await getCurrentUser();
  if (!user?.permissions.includes("catalog.manage")) return;
  updateTag(CATALOG_TAG);
}
