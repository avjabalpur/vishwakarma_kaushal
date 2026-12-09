"use client";

import { ChevronDown } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { localizedName, type CategoryItem, type TradeWithServices } from "@/features/catalog";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { useAfterSave, type AfterSave } from "../hooks/use-after-save";
import { PRICING_TYPES } from "../lib/pricing";
import { paiseToRupees, rupeesToPaise } from "../lib/steps";
import type { ProviderService } from "../types/onboarding";

type Draft = {
  pricingType: string;
  min: string;
  max: string;
  unit: string;
  notes: string;
  /** Per-visit only: no visit charge when work costing more than `waivedAbove` is booked in the same visit. */
  waives: boolean;
  waivedAbove: string;
};

const EMPTY_DRAFT: Draft = {
  pricingType: "per_visit",
  min: "",
  max: "",
  unit: "",
  notes: "",
  waives: false,
  waivedAbove: "",
};

function toDraft(service: ProviderService): Draft {
  return {
    pricingType: service.pricingType,
    min: paiseToRupees(service.priceMinPaise),
    max: paiseToRupees(service.priceMaxPaise),
    unit: service.unit ?? "",
    notes: service.notes ?? "",
    waives: service.visitFeeWaivedAbovePaise != null,
    waivedAbove: paiseToRupees(service.visitFeeWaivedAbovePaise),
  };
}

/** Pick services grouped by trade and set a price for each selected one. */
export function ServicesForm({
  trades,
  services,
  afterSave = "nextStep",
}: {
  trades: TradeWithServices[];
  services: ProviderService[];
  afterSave?: AfterSave;
}) {
  const t = useTranslations("providerOnboarding");
  const tCommon = useTranslations("common");
  const after = useAfterSave("services", afterSave);
  const { run, pending, error } = useMutation();
  const [selected, setSelected] = useState<Record<string, Draft>>(() =>
    Object.fromEntries(services.filter((s) => s.isActive).map((s) => [s.categoryId, toDraft(s)])),
  );

  const toggle = (id: string) =>
    setSelected((current) => {
      const next = { ...current };
      if (next[id]) delete next[id];
      else next[id] = { ...EMPTY_DRAFT };
      return next;
    });

  const update = (id: string, patch: Partial<Draft>) =>
    setSelected((current) => ({ ...current, [id]: { ...current[id], ...patch } }));

  const count = Object.keys(selected).length;

  return (
    <form
      onChange={after.markDirty}
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/me/provider/services", {
              body: {
                services: Object.entries(selected).map(([categoryId, d]) => ({
                  categoryId,
                  pricingType: d.pricingType,
                  priceMinPaise: d.pricingType === "on_inspection" ? null : rupeesToPaise(d.min),
                  priceMaxPaise: d.pricingType === "on_inspection" ? null : rupeesToPaise(d.max),
                  unit: d.unit.trim() || null,
                  notes: d.notes.trim() || null,
                  visitFeeWaivedAbovePaise:
                    d.pricingType === "per_visit" && d.waives ? rupeesToPaise(d.waivedAbove) : null,
                })),
              },
            }),
          { onSuccess: after.onSuccess },
        );
      }}
    >
      <p className="text-sm font-semibold" aria-live="polite">
        {t("services.selected", { count })}
      </p>
      <ul className="flex flex-col gap-3">
        {trades.map((trade) => (
          <TradeGroup key={trade.id} trade={trade} selected={selected} onToggle={toggle} onUpdate={update} />
        ))}
      </ul>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      {after.saved && <FormMessage tone="success">{tCommon("saved")}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} disabled={count === 0} className="self-start">
        {afterSave === "stay" ? t("saveOnly") : t("next")}
      </Button>
    </form>
  );
}

function TradeGroup({
  trade,
  selected,
  onToggle,
  onUpdate,
}: {
  trade: TradeWithServices;
  selected: Record<string, Draft>;
  onToggle: (id: string) => void;
  onUpdate: (id: string, patch: Partial<Draft>) => void;
}) {
  const locale = useLocale();
  const chosen = trade.services.filter((s) => selected[s.id]).length;
  const [open, setOpen] = useState(chosen > 0);

  return (
    <li className="rounded-(--radius-card) border border-border bg-surface">
      <button
        type="button"
        aria-expanded={open}
        onClick={() => setOpen((v) => !v)}
        className="flex min-h-12 w-full items-center gap-3 px-4 py-3 text-left"
      >
        <span className="flex-1 font-semibold">{localizedName(trade, locale)}</span>
        {chosen > 0 && <Badge variant="accent">{chosen}</Badge>}
        <ChevronDown
          className={open ? "size-5 rotate-180 transition" : "size-5 transition"}
          aria-hidden="true"
        />
      </button>
      {open && (
        <ul className="flex flex-col gap-2 border-t border-border p-3">
          {trade.services.map((service) => (
            <ServiceRow
              key={service.id}
              service={service}
              draft={selected[service.id]}
              onToggle={() => onToggle(service.id)}
              onUpdate={(patch) => onUpdate(service.id, patch)}
            />
          ))}
        </ul>
      )}
    </li>
  );
}

function ServiceRow({
  service,
  draft,
  onToggle,
  onUpdate,
}: {
  service: CategoryItem;
  draft: Draft | undefined;
  onToggle: () => void;
  onUpdate: (patch: Partial<Draft>) => void;
}) {
  const t = useTranslations("providerOnboarding.services");
  const locale = useLocale();

  return (
    <li className="rounded-lg border border-border p-3 has-checked:border-primary has-checked:bg-primary/5">
      <label className="flex min-h-8 cursor-pointer items-center gap-3">
        <input type="checkbox" className="size-5 accent-primary" checked={!!draft} onChange={onToggle} />
        <span className="font-medium">{localizedName(service, locale)}</span>
      </label>
      {draft && (
        <div className="mt-3 grid gap-3 sm:grid-cols-2">
          <Select
            label={t("pricingType")}
            value={draft.pricingType}
            onChange={(e) => onUpdate({ pricingType: e.target.value })}
          >
            {PRICING_TYPES.map((type) => (
              <option key={type} value={type}>
                {t(`pricing.${type}`)}
              </option>
            ))}
          </Select>
          {draft.pricingType === "per_unit" && (
            <Input
              label={t("unit")}
              hint={t("unitHint")}
              value={draft.unit}
              onChange={(e) => onUpdate({ unit: e.target.value })}
              maxLength={30}
              required
            />
          )}
          {draft.pricingType !== "on_inspection" && (
            <>
              <Input
                label={t("priceMin")}
                type="number"
                inputMode="numeric"
                min={0}
                value={draft.min}
                onChange={(e) => onUpdate({ min: e.target.value })}
                required
              />
              <Input
                label={t("priceMax")}
                type="number"
                inputMode="numeric"
                min={0}
                value={draft.max}
                onChange={(e) => onUpdate({ max: e.target.value })}
              />
            </>
          )}
          {draft.pricingType === "per_visit" && (
            <div className="flex flex-col gap-3 sm:col-span-2">
              <label className="flex cursor-pointer items-start gap-3 text-sm">
                <input
                  type="checkbox"
                  checked={draft.waives}
                  onChange={(e) => onUpdate({ waives: e.target.checked })}
                  className="mt-0.5 size-5 shrink-0 accent-primary"
                />
                <span>
                  <span className="font-medium">{t("waiveVisit")}</span>
                  <span className="block text-muted-foreground">{t("waiveVisitHelp")}</span>
                </span>
              </label>
              {draft.waives && (
                <div className="max-w-xs">
                  <Input
                    label={t("waivedAbove")}
                    type="number"
                    inputMode="numeric"
                    min={1}
                    value={draft.waivedAbove}
                    onChange={(e) => onUpdate({ waivedAbove: e.target.value })}
                    required
                  />
                </div>
              )}
            </div>
          )}
          <div className="sm:col-span-2">
            <Input
              label={t("notes")}
              value={draft.notes}
              onChange={(e) => onUpdate({ notes: e.target.value })}
              maxLength={500}
            />
          </div>
        </div>
      )}
    </li>
  );
}
