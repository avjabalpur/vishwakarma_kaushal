/** Today in India as yyyy-mm-dd, plus a number of days. */
export function indiaDate(daysAhead = 0): string {
  const now = new Date(Date.now() + daysAhead * 86_400_000);
  return new Intl.DateTimeFormat("en-CA", { timeZone: "Asia/Kolkata" }).format(now);
}

/** A booking date (yyyy-mm-dd) in the reader's language, e.g. "Thu, 10 Dec 2026". */
export function formatBookingDate(date: string, locale: string): string {
  return new Intl.DateTimeFormat(locale === "hi" ? "hi-IN" : "en-IN", {
    weekday: "short",
    day: "numeric",
    month: "short",
    year: "numeric",
    timeZone: "UTC",
  }).format(new Date(`${date}T00:00:00Z`));
}
