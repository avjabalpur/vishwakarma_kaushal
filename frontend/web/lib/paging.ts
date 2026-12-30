/** Whether a paged API result has another page after this one. */
export function hasNextPage(result: {
  page: number | string;
  pageSize: number | string;
  totalCount: number | string;
}) {
  return Number(result.page) * Number(result.pageSize) < Number(result.totalCount);
}

/** A page number from an untrusted caller (a Server Action argument): a whole number of 1 or more. */
export function toPageNumber(value: unknown): number {
  const page = Math.trunc(Number(value));
  return Number.isFinite(page) && page >= 1 ? page : 1;
}
