/** Search filters as URL query parameters (?q=&location=). Only non-empty, trimmed values are kept. */
export type SearchInput = { service: string; location: string };

const MAX_LENGTH = 80;

export function buildSearchQuery({ service, location }: SearchInput): Record<string, string> {
  const query: Record<string, string> = {};
  const q = service.trim().slice(0, MAX_LENGTH);
  const where = location.trim().slice(0, MAX_LENGTH);
  if (q) query.q = q;
  if (where) query.location = where;
  return query;
}

/** Reads a single, length-limited value from search params (they can be arrays or missing). */
export function readSearchParam(value: string | string[] | undefined): string | undefined {
  const single = Array.isArray(value) ? value[0] : value;
  const trimmed = single?.trim().slice(0, MAX_LENGTH);
  return trimmed ? trimmed : undefined;
}
