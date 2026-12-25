"use client";

import { Search } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { SortSelect } from "@/components/shared/sort-select";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { usePathname, useRouter } from "@/i18n/navigation";
import { listQuery, sortValue, type ListParams, type SortOption } from "@/lib/list-query";

const STATUSES = ["", "pending", "qualified", "to_pay", "cancelled"] as const;

/** Status and phone/name search, kept in the address so the list can be shared and reloaded. */
export function ReferralsFilter({
  initial,
  sortOptions,
}: {
  initial: ListParams & { status?: string };
  sortOptions: SortOption[];
}) {
  const t = useTranslations("referrals.admin.list");
  const router = useRouter();
  const pathname = usePathname();
  const [status, setStatus] = useState(initial.status ?? "");
  const [search, setSearch] = useState(initial.search ?? "");
  const [sort, setSort] = useState(sortValue(initial));

  const apply = (next: { status: string; search: string }) => {
    const query = listQuery(next.search, sort);
    if (next.status) query.status = next.status;
    router.replace({ pathname, query });
  };

  return (
    <form
      className="grid gap-3 sm:grid-cols-[1fr_12rem_12rem_auto] sm:items-end"
      onSubmit={(event) => {
        event.preventDefault();
        apply({ status, search });
      }}
    >
      <Input label={t("search")} type="search" value={search} onChange={(e) => setSearch(e.target.value)} />
      <Select
        label={t("status")}
        value={status}
        onChange={(e) => {
          setStatus(e.target.value);
          apply({ status: e.target.value, search });
        }}
      >
        {STATUSES.map((s) => (
          <option key={s} value={s}>
            {t(`filters.${s || "all"}`)}
          </option>
        ))}
      </Select>
      <SortSelect value={sort} onChange={setSort} options={sortOptions} />
      <Button type="submit" variant="outline">
        <Search className="size-4" aria-hidden="true" />
        {t("apply")}
      </Button>
    </form>
  );
}
