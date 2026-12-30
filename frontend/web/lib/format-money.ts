/** Formats paise as rupees with Indian digit grouping, e.g. 12500000 → "₹1,25,000"; paise show only when there are any (₹500.55). */
export function formatPaise(paise: number, locale: string): string {
  const digits = Math.round(paise) % 100 === 0 ? 0 : 2;
  return new Intl.NumberFormat(locale === "hi" ? "hi-IN" : "en-IN", {
    style: "currency",
    currency: "INR",
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  }).format(paise / 100);
}
