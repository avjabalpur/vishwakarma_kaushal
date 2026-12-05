/** Formats paise as rupees with Indian digit grouping, e.g. 12500000 → "₹1,25,000". */
export function formatPaise(paise: number, locale: string): string {
  return new Intl.NumberFormat(locale === "hi" ? "hi-IN" : "en-IN", {
    style: "currency",
    currency: "INR",
    maximumFractionDigits: 0,
  }).format(paise / 100);
}
