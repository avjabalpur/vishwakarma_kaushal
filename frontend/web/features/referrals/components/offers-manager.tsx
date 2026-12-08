"use client";

import { Pencil, Plus } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { formatPaise } from "@/lib/format-money";
import type { AdminOffer } from "../types/referral";
import { OfferForm, type OfferChoice } from "./offer-form";

type Status = "live" | "scheduled" | "ended" | "off";
const STATUS_BADGE = { live: "success", scheduled: "accent", ended: "neutral", off: "neutral" } as const;

function statusOf(offer: AdminOffer, nowMs: number): Status {
  if (!offer.isActive) return "off";
  if (offer.startsAt && new Date(offer.startsAt).getTime() > nowMs) return "scheduled";
  if (offer.endsAt && new Date(offer.endsAt).getTime() <= nowMs) return "ended";
  return "live";
}

/** Welcome offers for new customers. nowMs comes from the server so the status matches on both sides. */
export function OffersManager({
  offers,
  categories,
  cities,
  nowMs,
}: {
  offers: AdminOffer[];
  categories: OfferChoice[];
  cities: OfferChoice[];
  nowMs: number;
}) {
  const t = useTranslations("referrals.admin.offers");
  const [creating, setCreating] = useState(false);

  return (
    <div className="flex flex-col gap-4">
      <p className="rounded-lg bg-accent-soft px-4 py-3 text-sm text-navy-900">{t("notice")}</p>
      {creating ? (
        <Card className="p-5 sm:p-6">
          <h2 className="mb-4 text-lg font-bold">{t("newTitle")}</h2>
          <OfferForm categories={categories} cities={cities} onDone={() => setCreating(false)} />
        </Card>
      ) : (
        <div>
          <Button onClick={() => setCreating(true)}>
            <Plus className="size-4" aria-hidden="true" />
            {t("new")}
          </Button>
        </div>
      )}
      {offers.length === 0 ? (
        <p className="text-muted-foreground">{t("empty")}</p>
      ) : (
        <ul className="flex flex-col gap-3">
          {offers.map((offer) => (
            <li key={offer.id}>
              <OfferRow
                offer={offer}
                status={statusOf(offer, nowMs)}
                categories={categories}
                cities={cities}
              />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function OfferRow({
  offer,
  status,
  categories,
  cities,
}: {
  offer: AdminOffer;
  status: Status;
  categories: OfferChoice[];
  cities: OfferChoice[];
}) {
  const t = useTranslations("referrals.admin.offers");
  const locale = useLocale();
  const [editing, setEditing] = useState(false);
  const money = (paise: number | string | null | undefined) => formatPaise(Number(paise ?? 0), locale);

  const discount =
    offer.discountKind === "percent"
      ? offer.maxDiscountPaise
        ? t("summary.percentMax", { percent: Number(offer.percentOff), max: money(offer.maxDiscountPaise) })
        : t("summary.percent", { percent: Number(offer.percentOff) })
      : t("summary.flat", { amount: money(offer.flatOffPaise) });
  const limits = [
    t("summary.first", { count: Number(offer.firstBookings) }),
    Number(offer.minBookingPaise) > 0 ? t("summary.min", { amount: money(offer.minBookingPaise) }) : null,
    offer.validDaysAfterSignup ? t("summary.days", { days: Number(offer.validDaysAfterSignup) }) : null,
    offer.categoryId ? (locale === "hi" ? offer.categoryNameHi : offer.categoryNameEn) : t("allServices"),
    offer.regionId ? (locale === "hi" ? offer.regionNameHi : offer.regionNameEn) : t("allCities"),
  ].filter(Boolean);

  return (
    <Card className="flex flex-col gap-3 p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <span className="flex flex-wrap items-center gap-2 font-semibold">
            {locale === "hi" && offer.nameHi ? offer.nameHi : offer.nameEn}
            <Badge variant={STATUS_BADGE[status]}>{t(`status.${status}`)}</Badge>
          </span>
          <span className="text-sm">{discount}</span>
          <span className="text-xs text-muted-foreground">{limits.join(" · ")}</span>
        </div>
        <Button
          variant="ghost"
          size="icon"
          aria-label={t("edit", { name: offer.nameEn })}
          aria-expanded={editing}
          onClick={() => setEditing((v) => !v)}
        >
          <Pencil className="size-4" aria-hidden="true" />
        </Button>
      </div>
      {editing && (
        <div className="border-t border-border pt-4">
          <OfferForm offer={offer} categories={categories} cities={cities} onDone={() => setEditing(false)} />
        </div>
      )}
    </Card>
  );
}
