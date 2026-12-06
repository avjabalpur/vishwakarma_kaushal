import "server-only";
import { cacheLife, cacheTag } from "next/cache";
import { publicApi } from "@/services/api/public-client";
import { parsePublicSettings } from "../lib/parse-settings";
import { PUBLIC_SETTINGS_TAG, type PublicSettings } from "../types/public-settings";

/**
 * Public platform settings. The same for every visitor, so cached and part of the static shell.
 * An admin's save clears the tag at once; otherwise values refresh within minutes.
 */
export async function getPublicSettings(): Promise<PublicSettings> {
  "use cache";
  cacheLife("minutes");
  cacheTag(PUBLIC_SETTINGS_TAG);
  const { data } = await publicApi.GET("/api/v1/settings");
  return parsePublicSettings(data as Record<string, unknown> | undefined);
}
