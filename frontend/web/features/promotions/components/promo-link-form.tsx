"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { useMutation } from "@/hooks/use-mutation";
import { fromDateTimeLocal, toDateTimeLocal } from "@/lib/datetime-local";
import { browserApi } from "@/services/api/browser-client";
import type { AdminPromoLink, PromoLinkRequest } from "../types/promo-link";

/** A trade a QR code can open (/services?trade={slug}). */
export type PromoTrade = { slug: string; name: string };

type TargetKind = "home" | "services" | "trade" | "onboarding" | "custom";

const FIXED_TARGETS = { home: "/", services: "/services", onboarding: "/provider/onboarding" } as const;
const TRADE_PREFIX = "/services?trade=";

function kindOf(path: string, trades: PromoTrade[]): { kind: TargetKind; trade: string; custom: string } {
  const fixed = (Object.keys(FIXED_TARGETS) as (keyof typeof FIXED_TARGETS)[]).find(
    (k) => FIXED_TARGETS[k] === path,
  );
  if (fixed) return { kind: fixed, trade: "", custom: "" };
  const slug = path.startsWith(TRADE_PREFIX) ? path.slice(TRADE_PREFIX.length) : "";
  if (slug && trades.some((t) => t.slug === slug)) return { kind: "trade", trade: slug, custom: "" };
  return { kind: "custom", trade: "", custom: path };
}

/** Create (no link) or edit a QR code: name, the page it opens, dates and on/off. The code itself never changes. */
export function PromoLinkForm({
  link,
  trades,
  onDone,
}: {
  link?: AdminPromoLink;
  trades: PromoTrade[];
  onDone: () => void;
}) {
  const t = useTranslations("promotions.admin");
  const { run, pending, error } = useMutation();
  const initial = link
    ? kindOf(link.targetPath, trades)
    : { kind: "home" as TargetKind, trade: "", custom: "" };

  const [name, setName] = useState(link?.name ?? "");
  const [kind, setKind] = useState<TargetKind>(initial.kind);
  const [trade, setTrade] = useState(initial.trade || trades[0]?.slug || "");
  const [custom, setCustom] = useState(initial.custom);
  const [startsAt, setStartsAt] = useState(toDateTimeLocal(link?.startsAt));
  const [endsAt, setEndsAt] = useState(toDateTimeLocal(link?.endsAt));
  const [active, setActive] = useState(link?.isActive ?? true);

  const targetPath =
    kind === "trade" ? `${TRADE_PREFIX}${trade}` : kind === "custom" ? custom.trim() : FIXED_TARGETS[kind];
  const pathValid = /^\/(?!\/)/.test(targetPath) && !/[\s\\]/.test(targetPath) && targetPath.length <= 200;
  const datesValid = !startsAt || !endsAt || new Date(startsAt) < new Date(endsAt);
  const valid = name.trim() !== "" && pathValid && datesValid && (kind !== "trade" || trade !== "");

  const body: PromoLinkRequest = {
    name,
    targetPath,
    isActive: active,
    startsAt: fromDateTimeLocal(startsAt),
    endsAt: fromDateTimeLocal(endsAt),
  };

  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (!valid) return;
        void run(
          () =>
            link
              ? browserApi.PUT("/api/v1/admin/promo-links/{id}", { params: { path: { id: link.id } }, body })
              : browserApi.POST("/api/v1/admin/promo-links", { body }),
          { onSuccess: onDone },
        );
      }}
    >
      <div className="grid gap-3 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <Input
            label={t("name")}
            hint={t("nameHint")}
            value={name}
            maxLength={120}
            required
            onChange={(e) => setName(e.target.value)}
          />
        </div>
        <Select label={t("target")} value={kind} onChange={(e) => setKind(e.target.value as TargetKind)}>
          {(["home", "services", "trade", "onboarding", "custom"] as const).map((value) => (
            <option key={value} value={value}>
              {t(`targets.${value}`)}
            </option>
          ))}
        </Select>
        {kind === "trade" && (
          <Select label={t("trade")} value={trade} required onChange={(e) => setTrade(e.target.value)}>
            {trades.map((item) => (
              <option key={item.slug} value={item.slug}>
                {item.name}
              </option>
            ))}
          </Select>
        )}
        {kind === "custom" && (
          <Input
            label={t("customPath")}
            hint={t("customPathHint")}
            value={custom}
            maxLength={200}
            required
            error={custom && !pathValid ? t("customPathError") : undefined}
            onChange={(e) => setCustom(e.target.value)}
          />
        )}
        {(kind === "home" || kind === "services" || kind === "onboarding") && (
          <div className="hidden sm:block" />
        )}
        <Input
          label={t("startsAt")}
          hint={t("startsAtHint")}
          type="datetime-local"
          value={startsAt}
          onChange={(e) => setStartsAt(e.target.value)}
        />
        <Input
          label={t("endsAt")}
          hint={t("endsAtHint")}
          type="datetime-local"
          value={endsAt}
          error={!datesValid ? t("datesError") : undefined}
          onChange={(e) => setEndsAt(e.target.value)}
        />
      </div>
      <label className="flex min-h-11 cursor-pointer items-center gap-3">
        <input
          type="checkbox"
          className="size-5 accent-primary"
          checked={active}
          onChange={(e) => setActive(e.target.checked)}
        />
        <span>{t("active")}</span>
      </label>
      {link && <p className="text-sm text-muted-foreground">{t("codeFixed")}</p>}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={!valid || pending}>
          {link ? t("save") : t("create")}
        </Button>
        <Button type="button" variant="ghost" onClick={onDone}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
