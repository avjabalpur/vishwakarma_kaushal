import { z } from "zod";

/**
 * Environment variables, validated once. A missing or malformed value fails fast with a clear message.
 * NEXT_PUBLIC_* values are inlined into the browser bundle, so they must be referenced literally
 * (process.env.NEXT_PUBLIC_X), and must never contain secrets.
 */
const publicSchema = z.object({
  NEXT_PUBLIC_API_BASE_URL: z.url(),
  NEXT_PUBLIC_SITE_URL: z.url(),
  NEXT_PUBLIC_SHOW_DEMO_CONTENT: z.enum(["true", "false"]).default("false"),
});

export const publicEnv = publicSchema.parse({
  NEXT_PUBLIC_API_BASE_URL: process.env.NEXT_PUBLIC_API_BASE_URL,
  NEXT_PUBLIC_SITE_URL: process.env.NEXT_PUBLIC_SITE_URL,
  NEXT_PUBLIC_SHOW_DEMO_CONTENT: process.env.NEXT_PUBLIC_SHOW_DEMO_CONTENT,
});

export const showDemoContent = publicEnv.NEXT_PUBLIC_SHOW_DEMO_CONTENT === "true";
