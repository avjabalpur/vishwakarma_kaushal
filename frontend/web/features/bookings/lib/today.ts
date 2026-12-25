/** Today's date in India (yyyy-mm-dd), the same day the API uses for schedules. */
export function todayInIndia(now: Date = new Date()): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone: "Asia/Kolkata" }).format(now);
}
