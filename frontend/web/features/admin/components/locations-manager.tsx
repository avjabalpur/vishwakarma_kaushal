"use client";

import { ChevronDown, ExternalLink, ListChecks, MapPin, Pencil, Plus } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useId, useMemo, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { cn } from "@/lib/cn";
import { Link } from "@/i18n/navigation";
import { browserApi } from "@/services/api/browser-client";
import { withCatalogRefresh } from "../lib/with-catalog-refresh";
import type { AdminRegion } from "../types/admin";
import { HindiReviewedCheckbox } from "./hindi-reviewed-checkbox";

const STATUSES = ["hidden", "onboarding", "live"] as const;
type Status = (typeof STATUSES)[number];
type Filter = Status | "all";

const statusOf = (city: AdminRegion) => city.operatingStatus as Status;

/** Where the platform operates: every state with its cities, each hidden / onboarding / live. */
export function LocationsManager({ regions }: { regions: AdminRegion[] }) {
  const t = useTranslations("admin.locations");
  const locale = useLocale();
  const [query, setQuery] = useState("");
  const [filter, setFilter] = useState<Filter>("all");

  const cities = regions.filter((r) => r.kind === "city");
  const counts = Object.fromEntries(
    STATUSES.map((s) => [s, cities.filter((c) => statusOf(c) === s).length]),
  ) as Record<Status, number>;

  const states = useMemo(() => {
    const q = query.trim().toLowerCase();
    return regions
      .filter((r) => r.kind === "state")
      .map((state) => {
        const all = cities.filter((c) => c.parentId === state.id);
        const stateMatches = !q || state.nameEn.toLowerCase().includes(q) || state.nameHi.includes(q);
        const shown = all.filter(
          (c) =>
            (filter === "all" || statusOf(c) === filter) &&
            (stateMatches || c.nameEn.toLowerCase().includes(q) || c.nameHi.includes(q)),
        );
        return { state, all, shown, operating: all.filter((c) => statusOf(c) !== "hidden").length };
      })
      .filter((s) => (q || filter !== "all" ? s.shown.length > 0 : true))
      .sort(
        (a, b) =>
          b.operating - a.operating ||
          (locale === "hi" ? a.state.nameHi : a.state.nameEn).localeCompare(
            locale === "hi" ? b.state.nameHi : b.state.nameEn,
          ),
      );
  }, [regions, cities, query, filter, locale]);

  return (
    <div className="flex flex-col gap-5">
      <ul className="grid gap-3 sm:grid-cols-3">
        {(["live", "onboarding", "hidden"] as const).map((s) => (
          <li key={s}>
            <Card className="flex flex-col gap-1 p-4">
              <span className="text-2xl font-bold">{counts[s]}</span>
              <span className="text-sm font-semibold">{t(`status.${s}.label`)}</span>
              <span className="text-xs text-muted-foreground">{t(`status.${s}.help`)}</span>
            </Card>
          </li>
        ))}
      </ul>

      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <div className="sm:w-80">
          <Input label={t("search")} type="search" value={query} onChange={(e) => setQuery(e.target.value)} />
        </div>
        <div role="radiogroup" aria-label={t("filter")} className="flex flex-wrap gap-2 sm:mb-0.5">
          {(["all", "live", "onboarding", "hidden"] as const).map((f) => (
            <button
              key={f}
              type="button"
              role="radio"
              aria-checked={filter === f}
              onClick={() => setFilter(f)}
              className={cn(
                "min-h-11 rounded-full border px-4 text-sm font-semibold focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none",
                filter === f
                  ? "border-primary bg-primary text-primary-foreground"
                  : "border-border bg-surface hover:bg-background",
              )}
            >
              {f === "all" ? t("all") : t(`status.${f}.label`)}
            </button>
          ))}
        </div>
      </div>

      {states.length === 0 ? (
        <p className="text-muted-foreground">{t("noMatches")}</p>
      ) : (
        <div className="flex flex-col gap-3">
          {states.map(({ state, all, shown, operating }) => (
            <StateCard
              key={state.id}
              state={state}
              cities={shown}
              total={all.length}
              operating={operating}
              expanded={Boolean(query.trim()) || filter !== "all"}
            />
          ))}
        </div>
      )}
    </div>
  );
}

function StateCard({
  state,
  cities,
  total,
  operating,
  expanded,
}: {
  state: AdminRegion;
  cities: AdminRegion[];
  total: number;
  operating: number;
  expanded: boolean;
}) {
  const t = useTranslations("admin.locations");
  const locale = useLocale();
  const [open, setOpen] = useState(false);
  const [adding, setAdding] = useState(false);
  const panelId = useId();
  const isOpen = open || expanded;

  return (
    <Card className="flex flex-col">
      <button
        type="button"
        aria-expanded={isOpen}
        aria-controls={panelId}
        onClick={() => setOpen((v) => !v)}
        className="flex min-h-14 items-center gap-3 p-4 text-left focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
      >
        <ChevronDown
          className={cn("size-5 shrink-0 transition motion-reduce:transition-none", isOpen && "rotate-180")}
          aria-hidden="true"
        />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="truncate font-bold">{locale === "hi" ? state.nameHi : state.nameEn}</span>
          <span className="text-sm text-muted-foreground">{t("stateSummary", { total, operating })}</span>
        </span>
        {operating > 0 && <Badge variant="success">{t("operating")}</Badge>}
      </button>
      {isOpen && (
        <div id={panelId} className="flex flex-col gap-2 border-t border-border p-4">
          {cities.length === 0 && <p className="text-sm text-muted-foreground">{t("noCities")}</p>}
          <ul className="flex flex-col gap-2">
            {cities.map((city) => (
              <li key={city.id}>
                <CityRow city={city} />
              </li>
            ))}
          </ul>
          {adding ? (
            <div className="rounded-lg bg-background p-4">
              <p className="mb-3 font-semibold">
                {t("addCityIn", { state: locale === "hi" ? state.nameHi : state.nameEn })}
              </p>
              <CityForm stateId={state.id} onDone={() => setAdding(false)} />
            </div>
          ) : (
            <div>
              <Button variant="outline" size="sm" onClick={() => setAdding(true)}>
                <Plus className="size-4" aria-hidden="true" />
                {t("addCity")}
              </Button>
            </div>
          )}
        </div>
      )}
    </Card>
  );
}

function CityRow({ city }: { city: AdminRegion }) {
  const t = useTranslations("admin.locations");
  const locale = useLocale();
  const [editing, setEditing] = useState(false);
  const [pendingStatus, setPendingStatus] = useState<Status | null>(null);
  const { run, pending, error } = useMutation();
  const current = statusOf(city);
  const professionals = Number(city.approvedProviders) + Number(city.otherProviders);

  const save = (status: Status) =>
    run(
      () =>
        withCatalogRefresh(
          browserApi.PUT("/api/v1/admin/regions/cities/{id}/status", {
            params: { path: { id: city.id } },
            body: { status },
          }),
        ),
      { onSuccess: () => setPendingStatus(null) },
    );

  // Closing a city (fewer people can use it) with professionals in it asks first.
  const choose = (status: Status) => {
    if (status === current) return;
    const closes = STATUSES.indexOf(status) < STATUSES.indexOf(current);
    if (closes && professionals > 0) setPendingStatus(status);
    else void save(status);
  };

  const name = locale === "hi" ? city.nameHi : city.nameEn;
  return (
    <div className="flex flex-col gap-3 rounded-lg border border-border p-3">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex min-w-0 flex-col">
          <span className="flex items-center gap-2 font-semibold">
            <MapPin className="size-4 shrink-0 text-muted-foreground" aria-hidden="true" />
            {name}
            {!city.hindiReviewed && <Badge>{t("hindiDraft")}</Badge>}
          </span>
          <span className="text-xs text-muted-foreground">
            {locale === "hi" ? city.nameEn : city.nameHi} ·{" "}
            {t("professionals", {
              approved: Number(city.approvedProviders),
              registering: Number(city.otherProviders),
            })}{" "}
            · {t("radius", { km: Number(city.serviceRadiusKm) })} ·{" "}
            {city.serviceScope === "selected"
              ? t("services.summarySelected", { count: Number(city.selectedTrades) })
              : t("services.summaryAll")}
          </span>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <div
            role="radiogroup"
            aria-label={t("statusOf", { city: name })}
            className="flex rounded-full border border-border p-1"
          >
            {STATUSES.map((s) => (
              <button
                key={s}
                type="button"
                role="radio"
                aria-checked={current === s}
                disabled={pending}
                onClick={() => choose(s)}
                className={cn(
                  "min-h-9 rounded-full px-3 text-xs font-semibold focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none disabled:opacity-60 pointer-coarse:min-h-11",
                  current === s
                    ? s === "live"
                      ? "bg-success text-white"
                      : s === "onboarding"
                        ? "bg-accent text-accent-foreground"
                        : "bg-navy-900 text-white"
                    : "text-muted-foreground hover:bg-background",
                )}
              >
                {t(`status.${s}.label`)}
              </button>
            ))}
          </div>
          <Link
            href={{ pathname: "/admin/city-services", query: { city: city.id } }}
            aria-label={t("services.editFor", { city: name })}
            className={buttonVariants({ variant: "outline", size: "sm" })}
          >
            <ListChecks className="size-4" aria-hidden="true" />
            {t("services.button")}
          </Link>
          <Button
            variant="ghost"
            size="icon"
            aria-label={t("editCity", { city: name })}
            aria-expanded={editing}
            onClick={() => setEditing((v) => !v)}
          >
            <Pencil className="size-4" aria-hidden="true" />
          </Button>
        </div>
      </div>

      {pendingStatus && (
        <div
          role="alert"
          className="flex flex-col gap-3 rounded-lg border border-accent/40 bg-accent-soft p-3"
        >
          <p className="text-sm">{t(`confirm.${pendingStatus}`, { city: name, count: professionals })}</p>
          <div className="flex flex-wrap gap-2">
            <Button size="sm" disabled={pending} onClick={() => save(pendingStatus)}>
              {t("confirm.yes", { status: t(`status.${pendingStatus}.label`) })}
            </Button>
            <Button size="sm" variant="ghost" onClick={() => setPendingStatus(null)}>
              {t("cancel")}
            </Button>
          </div>
        </div>
      )}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      {editing && <CityForm city={city} onDone={() => setEditing(false)} />}
    </div>
  );
}

/** Add a city (stateId) or edit one (city): names, centre point and service radius. */
function CityForm({ stateId, city, onDone }: { stateId?: string; city?: AdminRegion; onDone: () => void }) {
  const t = useTranslations("admin.locations");
  const [nameEn, setNameEn] = useState(city?.nameEn ?? "");
  const [nameHi, setNameHi] = useState(city?.nameHi ?? "");
  const [lat, setLat] = useState(city?.latitude == null ? "" : String(city.latitude));
  const [lng, setLng] = useState(city?.longitude == null ? "" : String(city.longitude));
  const [radius, setRadius] = useState(String(city?.serviceRadiusKm ?? 25));
  const [hindiReviewed, setHindiReviewed] = useState(false);
  const { run, pending, error } = useMutation();

  const latitude = Number(lat);
  const longitude = Number(lng);
  const validPoint =
    lat.trim() !== "" &&
    lng.trim() !== "" &&
    latitude >= 6 &&
    latitude <= 38 &&
    longitude >= 68 &&
    longitude <= 98;
  const valid =
    nameEn.trim() !== "" &&
    nameHi.trim() !== "" &&
    validPoint &&
    Number(radius) >= 1 &&
    Number(radius) <= 200;
  const body = { nameEn, nameHi, latitude, longitude, serviceRadiusKm: Number(radius), hindiReviewed };

  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (!valid) return;
        void run(
          () =>
            city
              ? withCatalogRefresh(
                  browserApi.PUT("/api/v1/admin/regions/cities/{id}", {
                    params: { path: { id: city.id } },
                    body,
                  }),
                )
              : withCatalogRefresh(
                  browserApi.POST("/api/v1/admin/regions/cities", { body: { ...body, stateId } }),
                ),
          { onSuccess: onDone },
        );
      }}
    >
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          label={t("nameEn")}
          value={nameEn}
          maxLength={120}
          required
          onChange={(e) => setNameEn(e.target.value)}
        />
        <Input
          label={t("nameHi")}
          value={nameHi}
          maxLength={120}
          required
          lang="hi"
          onChange={(e) => setNameHi(e.target.value)}
        />
        <Input
          label={t("latitude")}
          type="number"
          step="any"
          inputMode="decimal"
          value={lat}
          required
          hint={t("latitudeHint")}
          onChange={(e) => setLat(e.target.value)}
        />
        <Input
          label={t("longitude")}
          type="number"
          step="any"
          inputMode="decimal"
          value={lng}
          required
          hint={t("longitudeHint")}
          onChange={(e) => setLng(e.target.value)}
        />
        <Input
          label={t("radiusLabel")}
          type="number"
          min={1}
          max={200}
          inputMode="numeric"
          value={radius}
          required
          hint={t("radiusHint")}
          onChange={(e) => setRadius(e.target.value)}
        />
      </div>
      {city && !city.hindiReviewed && (
        <HindiReviewedCheckbox checked={hindiReviewed} onChange={setHindiReviewed} />
      )}
      {validPoint && (
        <a
          href={`https://www.openstreetmap.org/?mlat=${latitude}&mlon=${longitude}#map=12/${latitude}/${longitude}`}
          target="_blank"
          rel="noopener noreferrer"
          className="tap-area inline-flex w-fit items-center gap-1.5 text-sm font-semibold text-primary hover:underline"
        >
          <ExternalLink className="size-4" aria-hidden="true" />
          {t("checkOnMap")}
        </a>
      )}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={!valid || pending}>
          {city ? t("save") : t("add")}
        </Button>
        <Button type="button" variant="ghost" onClick={onDone}>
          {t("cancel")}
        </Button>
      </div>
      {!city && <p className="text-xs text-muted-foreground">{t("newCityHidden")}</p>}
    </form>
  );
}
