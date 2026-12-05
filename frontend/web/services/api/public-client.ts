import "server-only";
import createClient from "openapi-fetch";
import { serverEnv } from "@/config/server-env";
import type { paths } from "./schema";

/** API client for public, user-independent data (no cookies), safe to cache across users. */
export const publicApi = createClient<paths>({
  baseUrl: serverEnv.API_BASE_URL,
  headers: { "X-VK-Client": "web" },
});
