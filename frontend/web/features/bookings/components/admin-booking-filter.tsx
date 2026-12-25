"use client";

import { Search } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState, type FormEvent } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { useRouter } from "@/i18n/navigation";
import { ADMIN_BOOKINGS_PATH } from "../lib/paths";
import { BOOKING_STATUSES } from "../types/booking";

/** Search and status for the admin booking list. Kept in the URL, so a filtered list can be shared. */
export function AdminBookingFilter({
  view,
  initial,
}: {
  /** The list view (tab) to keep while searching; "current" is the default and stays out of the URL. */
  view: string;
  initial: { search?: string; status?: string };
}) {
  const t = useTranslations("bookings.admin");
  const tStatus = useTranslations("bookings.status");
  const tCommon = useTranslations("common");
  const router = useRouter();
  const [search, setSearch] = useState(initial.search ?? "");
  const [status, setStatus] = useState(initial.status ?? "");

  function submit(event: FormEvent) {
    event.preventDefault();
    const query: Record<string, string> = {};
    if (view !== "current") query.view = view;
    if (search.trim()) query.search = search.trim();
    if (status) query.status = status;
    router.push({ pathname: ADMIN_BOOKINGS_PATH, query });
  }

  return (
    <form onSubmit={submit} className="flex flex-col gap-3 sm:flex-row sm:items-end">
      <div className="flex-1">
        <Input
          label={t("searchLabel")}
          placeholder={t("searchHint")}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          inputMode="search"
          maxLength={100}
        />
      </div>
      <Select label={t("statusLabel")} value={status} onChange={(e) => setStatus(e.target.value)}>
        <option value="">{tCommon("all")}</option>
        {BOOKING_STATUSES.map((value) => (
          <option key={value} value={value}>
            {tStatus(value)}
          </option>
        ))}
      </Select>
      <Button type="submit">
        <Search className="size-4" aria-hidden="true" />
        {tCommon("search")}
      </Button>
    </form>
  );
}
