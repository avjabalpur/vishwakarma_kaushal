/**
 * Environment variables for the browser and the server, checked once. A missing or malformed value fails fast with a
 * clear message. NEXT_PUBLIC_* values are inlined into the browser bundle, so they must be referenced literally
 * (process.env.NEXT_PUBLIC_X), and must never contain secrets.
 *
 * Checked by hand rather than with Zod: this file is part of every page, and Zod would add about 33 KB to each.
 */
export const publicEnv = {
  NEXT_PUBLIC_API_BASE_URL: requireUrl("NEXT_PUBLIC_API_BASE_URL", process.env.NEXT_PUBLIC_API_BASE_URL),
  NEXT_PUBLIC_SITE_URL: requireUrl("NEXT_PUBLIC_SITE_URL", process.env.NEXT_PUBLIC_SITE_URL),
};

function requireUrl(name: string, value: string | undefined): string {
  if (!value || !URL.canParse(value)) {
    throw new Error(`Environment variable ${name} must be a full URL, e.g. https://example.com`);
  }
  return value;
}
