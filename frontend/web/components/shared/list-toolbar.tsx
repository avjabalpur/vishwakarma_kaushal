"use client";

import { Search } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState, type FormEvent } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useRouter } from "@/i18n/navigation";
import { listQuery, sortValue, type ListParams, type SortOption } from "@/lib/list-query";
import { SortSelect } from "./sort-select";

type ListToolbarProps = {
  /** The list page. */
  pathname: string;
  /** Other filters in the URL to keep (for example the status chip). */
  keep?: Record<string, string | undefined>;
  initial: ListParams;
  sortOptions: SortOption[];
  /** What can be searched, shown as the placeholder. Leave out for a sort-only list. */
  searchHint?: string;
  /** The name of the list's own order in the sort menu. */
  defaultLabel?: string;
};

/**
 * Search and sort for a list (sort only without a searchHint). Both go into the URL, so the server filters and orders every
 * page the same way. The page keeps its scroll position.
 */
export function ListToolbar({
  pathname,
  keep = {},
  initial,
  sortOptions,
  searchHint,
  defaultLabel,
}: ListToolbarProps) {
  const t = useTranslations("common");
  const router = useRouter();
  const [search, setSearch] = useState(initial.search ?? "");
  const [sort, setSort] = useState(sortValue(initial));

  function submit(event: FormEvent) {
    event.preventDefault();
    const kept = Object.fromEntries(Object.entries(keep).filter(([, v]) => v)) as Record<string, string>;
    router.push({ pathname, query: { ...kept, ...listQuery(search, sort) } }, { scroll: false });
  }

  return (
    <form onSubmit={submit} className="flex flex-col gap-3 sm:flex-row sm:items-end">
      {searchHint !== undefined && (
        <div className="flex-1">
          <Input
            label={t("search")}
            placeholder={searchHint}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            inputMode="search"
            maxLength={100}
          />
        </div>
      )}
      <SortSelect value={sort} onChange={setSort} options={sortOptions} defaultLabel={defaultLabel} />
      {searchHint !== undefined ? (
        <Button type="submit">
          <Search className="size-4" aria-hidden="true" />
          {t("search")}
        </Button>
      ) : (
        <Button type="submit" variant="outline">
          {t("sort.apply")}
        </Button>
      )}
    </form>
  );
}
