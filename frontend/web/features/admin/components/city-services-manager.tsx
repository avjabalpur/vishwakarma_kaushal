"use client";

import { CheckCircle2 } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Select } from "@/components/ui/select";
import { usePathname, useRouter } from "@/i18n/navigation";
import type { AdminRegion } from "../types/admin";
import { CityServicesPanel } from "./city-services-panel";

const STATUS_BADGE = { live: "success", onboarding: "accent", hidden: "neutral" } as const;
type Status = keyof typeof STATUS_BADGE;

/**
 * Services by city: choose a city, then switch trades and services on or off there. The chosen city is kept in the
 * address (?city=) so the page can be linked from Locations and reloaded.
 */
export function CityServicesManager({
  regions,
  initialCityId,
}: {
  regions: AdminRegion[];
  initialCityId?: string;
}) {
  const t = useTranslations("admin.cityServices");
  const tl = useTranslations("admin.locations");
  const locale = useLocale();
  const router = useRouter();
  const pathname = usePathname();
  const name = (r: AdminRegion) => (locale === "hi" ? r.nameHi : r.nameEn);
  const byName = (a: AdminRegion, b: AdminRegion) => name(a).localeCompare(name(b), locale);

  const cities = regions.filter((r) => r.kind === "city");
  // States that have cities, the ones where we operate first; cities inside by name.
  const groups = regions
    .filter((r) => r.kind === "state")
    .map((state) => ({ state, cities: cities.filter((c) => c.parentId === state.id).sort(byName) }))
    .filter((g) => g.cities.length > 0)
    .sort((a, b) => byName(a.state, b.state));

  const fallback =
    cities.find((c) => c.operatingStatus === "live") ??
    cities.find((c) => c.operatingStatus === "onboarding");
  const [cityId, setCityId] = useState(
    cities.some((c) => c.id === initialCityId) ? initialCityId! : (fallback?.id ?? ""),
  );
  const [version, setVersion] = useState(0);
  const [saved, setSaved] = useState(false);
  const city = cities.find((c) => c.id === cityId);

  const choose = (id: string) => {
    setCityId(id);
    setSaved(false);
    router.replace(`${pathname}?city=${id}`, { scroll: false });
  };

  if (cities.length === 0) return <p className="text-muted-foreground">{t("noCities")}</p>;

  return (
    <div className="flex flex-col gap-4">
      <Card className="flex flex-col gap-3 p-4 sm:p-5">
        <Select
          label={t("city")}
          hint={t("cityHint")}
          value={cityId}
          onChange={(e) => choose(e.target.value)}
        >
          {!city && <option value="">{t("choose")}</option>}
          {groups.map(({ state, cities: list }) => (
            <optgroup key={state.id} label={name(state)}>
              {list.map((c) => (
                <option key={c.id} value={c.id}>
                  {name(c)} · {tl(`status.${c.operatingStatus as Status}.label`)}
                </option>
              ))}
            </optgroup>
          ))}
        </Select>
        {city && (
          <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
            <Badge variant={STATUS_BADGE[city.operatingStatus as Status] ?? "neutral"}>
              {tl(`status.${city.operatingStatus as Status}.label`)}
            </Badge>
            <span>
              {tl("professionals", {
                approved: Number(city.approvedProviders),
                registering: Number(city.otherProviders),
              })}
            </span>
            <span aria-hidden="true">·</span>
            <span>
              {city.serviceScope === "selected"
                ? tl("services.summarySelected", { count: Number(city.selectedTrades) })
                : tl("services.summaryAll")}
            </span>
          </div>
        )}
        {city?.operatingStatus === "hidden" && (
          <p className="text-sm text-muted-foreground">{t("hiddenNote")}</p>
        )}
      </Card>

      {saved && (
        <FormMessage tone="success">
          <span className="inline-flex items-center gap-2">
            <CheckCircle2 className="size-4" aria-hidden="true" />
            {t("saved", { city: city ? name(city) : "" })}
          </span>
        </FormMessage>
      )}

      {city && (
        <Card className="p-2 sm:p-3">
          <CityServicesPanel
            key={`${city.id}-${version}`}
            city={city}
            onSaved={() => {
              setSaved(true);
              setVersion((v) => v + 1);
            }}
            onDone={() => {
              setSaved(false);
              setVersion((v) => v + 1);
            }}
          />
        </Card>
      )}
    </div>
  );
}
