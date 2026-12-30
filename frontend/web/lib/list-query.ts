/** Search and sort of a list, as kept in the URL (`search`, `sort`, `dir`) and sent to the API. */
export type ListParams = { search?: string; sort?: string; dir?: "asc" | "desc" };

/** A choice in a list's "Sort by" menu: value is `field:dir` (empty = the list's own order). */
export type SortOption = { value: string; label: string };

type RawParams = Record<string, string | string[] | undefined>;

const first = (value: string | string[] | undefined) => (Array.isArray(value) ? value[0] : value);

/** Reads search and sort from page search params. The API ignores sort fields a list does not allow. */
export function readListParams(params: RawParams): ListParams {
  const search = first(params.search)?.trim().slice(0, 100);
  const sort = first(params.sort)?.trim();
  return {
    search: search || undefined,
    sort: sort && /^[A-Za-z]{1,30}$/.test(sort) ? sort : undefined,
    dir: first(params.dir) === "desc" ? "desc" : first(params.dir) === "asc" ? "asc" : undefined,
  };
}

/** The `field:dir` value of the current sort for a sort menu, or "" for the list's own order. */
export function sortValue(params: ListParams): string {
  return params.sort ? `${params.sort}:${params.dir ?? "asc"}` : "";
}

/** URL query entries for search and a sort menu value. */
export function listQuery(search: string, sort: string): Record<string, string> {
  const query: Record<string, string> = {};
  if (search.trim()) query.search = search.trim();
  const [field, dir] = sort.split(":");
  if (field) {
    query.sort = field;
    query.dir = dir === "desc" ? "desc" : "asc";
  }
  return query;
}

/** URL query entries that keep the current search and sort, e.g. on filter chips. */
export function keepListQuery(params: ListParams): Record<string, string> {
  return listQuery(params.search ?? "", sortValue(params));
}
