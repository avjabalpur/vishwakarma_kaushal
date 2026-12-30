export const LOGIN_PATH = "/login";
export const AFTER_LOGIN_PATH = "/account";
/** Where a customer who has not finished onboarding is sent from the customer area. */
export const CUSTOMER_ONBOARDING_PATH = "/customer/onboarding";

/** Pages that need a signed-in user; proxy.ts sends visitors without a session to the login page. */
export const PROTECTED_PATH_PREFIXES = ["/account", "/customer", "/provider", "/admin"] as const;

/**
 * Only same-site relative paths are allowed as a post-login destination (prevents open redirects such as
 * ?next=https://evil.example or ?next=//evil.example).
 */
export function safeNextPath(next: string | null | undefined): string {
  if (!next || !next.startsWith("/") || next.startsWith("//") || next.startsWith("/\\")) {
    return AFTER_LOGIN_PATH;
  }
  return next;
}

/** Request header the proxy sets when the API could not renew a session (so it is unknown, not signed out). */
export const SESSION_UNAVAILABLE_HEADER = "x-vk-session-unavailable";
