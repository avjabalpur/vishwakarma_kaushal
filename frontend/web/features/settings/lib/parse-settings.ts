import type { PublicSettings } from "../types/public-settings";

/** Safe values when the API is unreachable or a key is missing: everything off, nothing shown. */
export const DEFAULT_PUBLIC_SETTINGS: PublicSettings = {
  joiningFee: { enabled: false, amountPaise: 0 },
  welcomeKitEnabled: false,
  support: { phone: "", email: "" },
};

const bool = (value: unknown, fallback: boolean) => (typeof value === "boolean" ? value : fallback);
const num = (value: unknown, fallback: number) =>
  typeof value === "number" && Number.isFinite(value) ? value : fallback;
const text = (value: unknown, fallback: string) => (typeof value === "string" ? value : fallback);

/** Maps the API's key/value object (e.g. "provider.joining_fee.enabled") to {@link PublicSettings}. */
export function parsePublicSettings(raw: Record<string, unknown> | null | undefined): PublicSettings {
  const d = DEFAULT_PUBLIC_SETTINGS;
  if (!raw) return d;
  return {
    joiningFee: {
      enabled: bool(raw["provider.joining_fee.enabled"], d.joiningFee.enabled),
      amountPaise: num(raw["provider.joining_fee.amount_paise"], d.joiningFee.amountPaise),
    },
    welcomeKitEnabled: bool(raw["provider.welcome_kit.enabled"], d.welcomeKitEnabled),
    support: {
      phone: text(raw["support.phone"], d.support.phone),
      email: text(raw["support.email"], d.support.email),
    },
  };
}
