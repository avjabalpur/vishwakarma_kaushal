/** "2026-12-08T09:30:00Z" → "2026-12-08T15:00" in the browser's time zone (a datetime-local input value). */
export function toDateTimeLocal(iso: string | null | undefined): string {
  if (!iso) return "";
  const date = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/** A datetime-local input value (browser time zone) → ISO string in UTC; empty → null. */
export function fromDateTimeLocal(local: string): string | null {
  return local ? new Date(local).toISOString() : null;
}
