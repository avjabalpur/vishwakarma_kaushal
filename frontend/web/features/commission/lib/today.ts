/** Today's date in India (yyyy-MM-dd), the calendar due dates are counted in. */
export function todayInIndia(now = new Date()): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone: "Asia/Kolkata" }).format(now);
}

/** Whole days from today (in India) to a yyyy-MM-dd date; negative when it has passed. */
export function daysUntil(date: string, now = new Date()): number {
  return Math.round(
    (Date.parse(`${date}T00:00:00Z`) - Date.parse(`${todayInIndia(now)}T00:00:00Z`)) / 86_400_000,
  );
}
