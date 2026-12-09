"use client";

import { MapPin } from "lucide-react";
import { useSearchParams } from "next/navigation";
import { useTranslations } from "next-intl";
import { useTransition } from "react";
import { usePathname, useRouter } from "@/i18n/navigation";
import { chooseCity } from "../actions/choose-city";
import type { CityOption } from "../types/city";

/** The city dropdown: choosing a city applies it at once and remembers it (cookie and, when signed in, the account). */
export function CitySelect({ cities, selectedId }: { cities: CityOption[]; selectedId: string | null }) {
  const t = useTranslations("services.city");
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const [pending, startTransition] = useTransition();

  function change(id: string) {
    const query: Record<string, string> = {};
    searchParams.forEach((value, key) => {
      if (key !== "city" && key !== "page" && key !== "location") query[key] = value;
    });
    query.city = id;
    startTransition(async () => {
      await chooseCity(id);
      router.replace({ pathname, query });
    });
  }

  return (
    <label className="flex flex-col gap-1.5 sm:max-w-xs">
      <span className="flex items-center gap-1.5 text-sm font-medium">
        <MapPin className="size-4 text-primary" aria-hidden="true" />
        {t("label")}
      </span>
      <select
        name="city"
        value={selectedId ?? ""}
        onChange={(e) => change(e.target.value)}
        disabled={pending}
        aria-busy={pending}
        className="h-11 rounded-(--radius-control) border border-border bg-surface px-3 text-base font-medium focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none disabled:opacity-60"
      >
        <option value="" disabled>
          {t("placeholder")}
        </option>
        {cities.map((city) => (
          <option key={city.id} value={city.id}>
            {city.name}
          </option>
        ))}
      </select>
    </label>
  );
}
