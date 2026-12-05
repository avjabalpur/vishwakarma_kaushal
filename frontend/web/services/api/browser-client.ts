import createClient from "openapi-fetch";
import { publicEnv } from "@/config/env";
import type { paths } from "./schema";

/**
 * API client for Client Components. The browser sends the API's httpOnly token cookies automatically
 * (credentials: "include"); "X-VK-Client: web" tells the API to use cookies and satisfies its CSRF check.
 */
export const browserApi = createClient<paths>({
  baseUrl: publicEnv.NEXT_PUBLIC_API_BASE_URL,
  credentials: "include",
  headers: { "X-VK-Client": "web" },
});
