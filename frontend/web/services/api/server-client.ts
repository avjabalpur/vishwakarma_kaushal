import "server-only";
import createClient from "openapi-fetch";
import { cookies } from "next/headers";
import { serverEnv } from "@/config/server-env";
import type { paths } from "./schema";

/**
 * API client for Server Components and Server Actions. Sends the signed-in user's access token
 * (read from the httpOnly cookie the API set) as a Bearer token. Never cache its results across users.
 */
export async function getServerApi() {
  const accessToken = (await cookies()).get(serverEnv.ACCESS_COOKIE_NAME)?.value;
  return createClient<paths>({
    baseUrl: serverEnv.API_BASE_URL,
    headers: {
      "X-VK-Client": "web",
      ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
    },
  });
}
