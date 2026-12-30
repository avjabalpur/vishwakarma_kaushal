"use client";

import { Search } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState, type FormEvent } from "react";
import { SortSelect } from "@/components/shared/sort-select";
import { Button } from "@/components/ui/button";
import { useRouter } from "@/i18n/navigation";
import { listQuery, sortValue, type ListParams, type SortOption } from "@/lib/list-query";

type UsersFilterProps = {
  roles: { code: string; name: string }[];
  initial: ListParams & { role?: string; status?: string };
  sortOptions: SortOption[];
};

const fieldClass =
  "border-border bg-surface h-11 rounded-(--radius-control) border px-3 text-sm pointer-coarse:text-base focus-visible:outline-2 focus-visible:outline-ring";

/** Filters live in the URL, so a filtered list can be shared and survives a refresh. */
export function UsersFilter({ roles, initial, sortOptions }: UsersFilterProps) {
  const t = useTranslations("admin.users");
  const tCommon = useTranslations("common");
  const router = useRouter();
  const [search, setSearch] = useState(initial.search ?? "");
  const [role, setRole] = useState(initial.role ?? "");
  const [status, setStatus] = useState(initial.status ?? "");
  const [sort, setSort] = useState(sortValue(initial));

  function submit(event: FormEvent) {
    event.preventDefault();
    const query = listQuery(search, sort);
    if (role) query.role = role;
    if (status) query.status = status;
    router.push({ pathname: "/admin/users", query });
  }

  return (
    <form onSubmit={submit} className="grid gap-3 sm:grid-cols-3 sm:items-end lg:flex">
      <label className="flex min-w-0 flex-1 flex-col gap-1 text-sm font-medium sm:col-span-3">
        {t("searchLabel")}
        <input
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className={fieldClass}
          inputMode="search"
        />
      </label>
      <label className="flex min-w-0 flex-col gap-1 text-sm font-medium">
        {t("roleLabel")}
        <select value={role} onChange={(e) => setRole(e.target.value)} className={fieldClass}>
          <option value="">{tCommon("all")}</option>
          {roles.map((r) => (
            <option key={r.code} value={r.code}>
              {r.name}
            </option>
          ))}
        </select>
      </label>
      <label className="flex min-w-0 flex-col gap-1 text-sm font-medium">
        {t("statusLabel")}
        <select value={status} onChange={(e) => setStatus(e.target.value)} className={fieldClass}>
          <option value="">{tCommon("all")}</option>
          <option value="active">{t("statuses.active")}</option>
          <option value="blocked">{t("statuses.blocked")}</option>
        </select>
      </label>
      <SortSelect
        value={sort}
        onChange={setSort}
        options={sortOptions}
        className="h-11 min-w-0 text-sm pointer-coarse:text-base"
      />
      <Button type="submit" className="sm:col-span-3">
        <Search className="size-4" aria-hidden="true" />
        {tCommon("search")}
      </Button>
    </form>
  );
}
