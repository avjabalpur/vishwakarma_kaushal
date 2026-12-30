"use client";

import { ChevronDown } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useEffect, useId, useMemo, useRef, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { useMutation } from "@/hooks/use-mutation";
import { cn } from "@/lib/cn";
import { browserApi } from "@/services/api/browser-client";
import { withCatalogRefresh } from "../lib/with-catalog-refresh";
import type { AdminRegion, AdminRegionService, AdminRegionServices } from "../types/admin";

type Scope = "all" | "selected";
type Trade = AdminRegionService & { services: AdminRegionService[] };

const nameOf = (item: AdminRegionService, locale: string) => (locale === "hi" ? item.nameHi : item.nameEn);

/**
 * Which services a city offers: all, or selected trades and services. A ticked trade covers all its services (also ones
 * added later). Narrowing a city never changes professionals' services; customers just stop finding them there.
 */
export function CityServicesPanel({
  city,
  onDone,
  onSaved = onDone,
}: {
  city: AdminRegion;
  /** Cancel (and save, unless onSaved is given). */
  onDone: () => void;
  onSaved?: () => void;
}) {
  const t = useTranslations("admin.locations.services");
  const [data, setData] = useState<AdminRegionServices | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let active = true;
    browserApi
      .GET("/api/v1/admin/regions/cities/{id}/services", { params: { path: { id: city.id } } })
      .then(({ data: result }) => {
        if (!active) return;
        if (result) setData(result);
        else setFailed(true);
      })
      .catch(() => active && setFailed(true));
    return () => {
      active = false;
    };
  }, [city.id]);

  if (failed) return <FormMessage tone="error">{t("loadFailed")}</FormMessage>;
  if (!data) {
    return (
      <p className="text-sm text-muted-foreground" role="status">
        {t("loading")}
      </p>
    );
  }
  return <ServicesEditor city={city} data={data} onDone={onDone} onSaved={onSaved} />;
}

function ServicesEditor({
  city,
  data,
  onDone,
  onSaved,
}: {
  city: AdminRegion;
  data: AdminRegionServices;
  onDone: () => void;
  onSaved: () => void;
}) {
  const t = useTranslations("admin.locations.services");
  const tl = useTranslations("admin.locations");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const [scope, setScope] = useState<Scope>(data.serviceScope === "selected" ? "selected" : "all");
  const [selected, setSelected] = useState<Set<string>>(
    () => new Set(data.items.filter((i) => i.selected).map((i) => i.id)),
  );
  const [confirming, setConfirming] = useState(false);

  const trades = useMemo<Trade[]>(
    () =>
      data.items
        .filter((i) => !i.parentId)
        .map((trade) => ({ ...trade, services: data.items.filter((i) => i.parentId === trade.id) })),
    [data.items],
  );

  const offered = (service: AdminRegionService) =>
    scope === "all" || selected.has(service.id) || (!!service.parentId && selected.has(service.parentId));

  // Services professionals here offer that this change would stop showing to customers.
  const turnedOff = data.items.filter((i) => i.parentId && Number(i.providers) > 0 && !offered(i));
  const canSave = scope === "all" || selected.size > 0;

  const toggleTrade = (trade: Trade) =>
    setSelected((current) => {
      const next = new Set(current);
      const tradeOn = next.has(trade.id);
      trade.services.forEach((s) => next.delete(s.id));
      if (tradeOn) next.delete(trade.id);
      else next.add(trade.id);
      return next;
    });

  // Unticking one service of a ticked trade keeps the trade's other services.
  const toggleService = (trade: Trade, service: AdminRegionService) =>
    setSelected((current) => {
      const next = new Set(current);
      if (next.has(trade.id)) {
        next.delete(trade.id);
        trade.services.filter((s) => s.id !== service.id).forEach((s) => next.add(s.id));
      } else if (next.has(service.id)) {
        next.delete(service.id);
      } else {
        next.add(service.id);
        if (trade.services.every((s) => next.has(s.id))) {
          trade.services.forEach((s) => next.delete(s.id));
          next.add(trade.id);
        }
      }
      return next;
    });

  const save = () =>
    run(
      () =>
        withCatalogRefresh(
          browserApi.PUT("/api/v1/admin/regions/cities/{id}/services", {
            params: { path: { id: city.id } },
            body: { scope, categoryIds: scope === "selected" ? [...selected] : [] },
          }),
        ),
      { onSuccess: onSaved },
    );

  const cityName = locale === "hi" ? city.nameHi : city.nameEn;
  return (
    <form
      className="flex flex-col gap-4 rounded-lg bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (!canSave) return;
        if (turnedOff.length > 0 && !confirming) setConfirming(true);
        else void save();
      }}
    >
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">{t("title", { city: cityName })}</legend>
        {(["all", "selected"] as const).map((value) => (
          <label
            key={value}
            className="flex min-h-11 cursor-pointer items-start gap-3 rounded-lg border border-border bg-surface p-3 has-checked:border-primary"
          >
            <input
              type="radio"
              name={`scope-${city.id}`}
              value={value}
              checked={scope === value}
              onChange={() => {
                setScope(value);
                setConfirming(false);
              }}
              className="mt-0.5 size-5 accent-primary"
            />
            <span className="flex flex-col">
              <span className="font-medium">{t(`scope.${value}.label`)}</span>
              <span className="text-sm text-muted-foreground">{t(`scope.${value}.help`)}</span>
            </span>
          </label>
        ))}
      </fieldset>

      {scope === "selected" && (
        <div className="flex flex-col gap-2">
          <p className="text-sm text-muted-foreground">{t("tradeHint")}</p>
          <ul className="flex flex-col gap-2">
            {trades.map((trade) => (
              <TradeItem
                key={trade.id}
                trade={trade}
                selected={selected}
                onToggleTrade={() => {
                  toggleTrade(trade);
                  setConfirming(false);
                }}
                onToggleService={(service) => {
                  toggleService(trade, service);
                  setConfirming(false);
                }}
              />
            ))}
          </ul>
          {selected.size === 0 && <p className="text-sm text-danger-strong">{t("chooseOne")}</p>}
        </div>
      )}

      {confirming && (
        <div
          role="alert"
          className="flex flex-col gap-2 rounded-lg border border-accent/40 bg-accent-soft p-3 text-sm"
        >
          <p>{t("confirm", { city: cityName })}</p>
          <ul className="list-disc ps-5">
            {turnedOff.map((s) => (
              <li key={s.id}>{t("affected", { service: nameOf(s, locale), count: Number(s.providers) })}</li>
            ))}
          </ul>
        </div>
      )}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={!canSave || pending}>
          {confirming ? t("confirmSave") : tl("save")}
        </Button>
        <Button type="button" variant="ghost" onClick={onDone}>
          {tl("cancel")}
        </Button>
      </div>
    </form>
  );
}

function TradeItem({
  trade,
  selected,
  onToggleTrade,
  onToggleService,
}: {
  trade: Trade;
  selected: Set<string>;
  onToggleTrade: () => void;
  onToggleService: (service: AdminRegionService) => void;
}) {
  const t = useTranslations("admin.locations.services");
  const locale = useLocale();
  const panelId = useId();
  const tradeOn = selected.has(trade.id);
  const chosen = tradeOn ? trade.services.length : trade.services.filter((s) => selected.has(s.id)).length;
  const [open, setOpen] = useState(chosen > 0 && !tradeOn);
  const checkbox = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (checkbox.current) checkbox.current.indeterminate = !tradeOn && chosen > 0;
  }, [tradeOn, chosen]);

  const tradeName = nameOf(trade, locale);
  return (
    <li className="rounded-lg border border-border bg-surface">
      <div className="flex items-center gap-3 p-3">
        <label className="flex min-h-8 flex-1 cursor-pointer items-center gap-3">
          <input
            ref={checkbox}
            type="checkbox"
            className="size-5 accent-primary"
            checked={tradeOn}
            onChange={onToggleTrade}
          />
          <span className="flex flex-col">
            <span className="font-semibold">{tradeName}</span>
            <span className="text-xs text-muted-foreground">
              {t("chosenOf", { chosen, total: trade.services.length })}
            </span>
          </span>
        </label>
        {Number(trade.providers) > 0 && <Badge>{t("providers", { count: Number(trade.providers) })}</Badge>}
        <button
          type="button"
          aria-expanded={open}
          aria-controls={panelId}
          aria-label={t("showServices", { trade: tradeName })}
          onClick={() => setOpen((v) => !v)}
          className="flex size-11 items-center justify-center rounded-full hover:bg-background focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        >
          <ChevronDown
            className={cn("size-5 transition motion-reduce:transition-none", open && "rotate-180")}
            aria-hidden="true"
          />
        </button>
      </div>
      {open && (
        <ul id={panelId} className="grid gap-1 border-t border-border p-3 sm:grid-cols-2">
          {trade.services.map((service) => (
            <li key={service.id}>
              <label className="flex min-h-11 cursor-pointer items-center gap-3 rounded-md px-2 hover:bg-background">
                <input
                  type="checkbox"
                  className="size-5 accent-primary"
                  checked={tradeOn || selected.has(service.id)}
                  onChange={() => onToggleService(service)}
                />
                <span className="flex-1 text-sm">{nameOf(service, locale)}</span>
                {Number(service.providers) > 0 && (
                  <span className="text-xs text-muted-foreground">
                    {t("providers", { count: Number(service.providers) })}
                  </span>
                )}
              </label>
            </li>
          ))}
        </ul>
      )}
    </li>
  );
}
