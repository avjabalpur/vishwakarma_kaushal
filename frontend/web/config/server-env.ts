import "server-only";
import { z } from "zod";

/** Server-only environment variables (never sent to the browser). */
const serverSchema = z.object({
  API_BASE_URL: z.url(),
  ACCESS_COOKIE_NAME: z.string().min(1).default("vk_at"),
  REFRESH_COOKIE_NAME: z.string().min(1).default("vk_rt"),
});

export const serverEnv = serverSchema.parse({
  API_BASE_URL: process.env.API_BASE_URL,
  ACCESS_COOKIE_NAME: process.env.ACCESS_COOKIE_NAME,
  REFRESH_COOKIE_NAME: process.env.REFRESH_COOKIE_NAME,
});
