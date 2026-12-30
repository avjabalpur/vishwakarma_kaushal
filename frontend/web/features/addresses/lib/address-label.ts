export const ADDRESS_LABELS = ["home", "work", "other"] as const;
export type AddressLabel = (typeof ADDRESS_LABELS)[number];

/** The known name of an address ("home", "work", "other"), which has a translation; null for any other text. */
export function knownAddressLabel(label: string | null | undefined): AddressLabel | null {
  const value = label?.toLowerCase();
  return ADDRESS_LABELS.find((known) => known === value) ?? null;
}
