"use client";

import { Search } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState, type FormEvent } from "react";
import { Button } from "@/components/ui/button";
import { useRouter } from "@/i18n/navigation";
import { FOLLOW_UPS, PROVIDER_STATUSES } from "../lib/provider-status";
import type { ProviderFilters } from "../types/admin";

type Option = { id: string; name: string };

const fieldClass =
  "border-border bg-surface h-11 rounded-(--radius-control) border px-3 text-sm focus-visible:outline-2 focus-visible:outline-ring";

/** Filters live in the URL, so a filtered list can be shared and survives a refresh. */
export function ProvidersFilter({
  cities,
  trades,
  initial,
}: {
  cities: Option[];
  trades: Option[];
  initial: ProviderFilters;
}) {
  const t = useTranslations("admin.providers");
  const tCommon = useTranslations("common");
  const router = useRouter();
  const [search, setSearch] = useState(initial.search ?? "");
  const [status, setStatus] = useState(initial.status ?? "");
  const [regionId, setRegionId] = useState(initial.regionId ?? "");
  const [categoryId, setCategoryId] = useState(initial.categoryId ?? "");
  const [followUp, setFollowUp] = useState(initial.followUp ?? "");

  function submit(event: FormEvent) {
    event.preventDefault();
    const query = Object.fromEntries(
      Object.entries({ search: search.trim(), status, regionId, categoryId, followUp }).filter(([, v]) => v),
    );
    router.push({ pathname: "/admin/providers", query });
  }

  const select = (label: string, value: string, onChange: (v: string) => void, options: Option[]) => (
    <label className="flex flex-col gap-1 text-sm font-medium">
      {label}
      <select value={value} onChange={(e) => onChange(e.target.value)} className={`${fieldClass} min-w-0`}>
        <option value="">{tCommon("all")}</option>
        {options.map((o) => (
          <option key={o.id} value={o.id}>
            {o.name}
          </option>
        ))}
      </select>
    </label>
  );

  return (
    <form
      onSubmit={submit}
      className="grid gap-3 sm:grid-cols-2 lg:grid-cols-[minmax(0,2fr)_repeat(4,minmax(0,1fr))_auto] lg:items-end"
    >
      <label className="flex flex-col gap-1 text-sm font-medium sm:col-span-2 lg:col-span-1">
        {t("searchLabel")}
        <input
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className={fieldClass}
          inputMode="search"
        />
      </label>
      {select(
        t("statusLabel"),
        status,
        setStatus,
        PROVIDER_STATUSES.map((s) => ({ id: s, name: t(`statuses.${s}`) })),
      )}
      {select(t("cityLabel"), regionId, setRegionId, cities)}
      {select(t("tradeLabel"), categoryId, setCategoryId, trades)}
      {select(
        t("followUpLabel"),
        followUp,
        setFollowUp,
        FOLLOW_UPS.map((f) => ({ id: f, name: t(`followUps.${f}`) })),
      )}
      <Button type="submit">
        <Search className="size-4" aria-hidden="true" />
        {t("apply")}
      </Button>
    </form>
  );
}
