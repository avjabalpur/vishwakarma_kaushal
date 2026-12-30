import type { Address } from "../types/address";

/** The address in one line, with the city in the reader's language. */
export function addressText(address: Address, locale: string): string {
  const city = locale === "hi" ? (address.cityNameHi ?? address.city) : address.city;
  return [address.line1, address.line2, address.landmark, address.locality, city, address.pincode]
    .filter(Boolean)
    .join(", ");
}
