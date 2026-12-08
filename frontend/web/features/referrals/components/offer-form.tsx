"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { useMutation } from "@/hooks/use-mutation";
import { fromDateTimeLocal, toDateTimeLocal } from "@/lib/datetime-local";
import { browserApi } from "@/services/api/browser-client";
import type { AdminOffer, OfferRequest } from "../types/referral";

/** A choice for the service and city limits. A service has a parent trade. */
export type OfferChoice = { id: string; nameEn: string; nameHi: string; group?: string };

const rupees = (paise: number | string | null | undefined) => (paise ? String(Number(paise) / 100) : "");
const paise = (value: string) => (value === "" ? null : Math.round(Number(value) * 100));
const inRange = (value: string, min: number, max: number, optional = true) =>
  (optional && value === "") || (Number(value) >= min && Number(value) <= max && value !== "");

/** Create (no offer) or edit a welcome offer. */
export function OfferForm({
  offer,
  categories,
  cities,
  onDone,
}: {
  offer?: AdminOffer;
  categories: OfferChoice[];
  cities: OfferChoice[];
  onDone: () => void;
}) {
  const t = useTranslations("referrals.admin.offers");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const name = (c: OfferChoice) => (locale === "hi" ? c.nameHi : c.nameEn);

  const [nameEn, setNameEn] = useState(offer?.nameEn ?? "");
  const [nameHi, setNameHi] = useState(offer?.nameHi ?? "");
  const [kind, setKind] = useState<"percent" | "flat">(offer?.discountKind === "flat" ? "flat" : "percent");
  const [percent, setPercent] = useState(offer?.percentOff ? String(offer.percentOff) : "");
  const [maxOff, setMaxOff] = useState(rupees(offer?.maxDiscountPaise));
  const [flatOff, setFlatOff] = useState(rupees(offer?.flatOffPaise));
  const [minBooking, setMinBooking] = useState(rupees(offer?.minBookingPaise));
  const [firstBookings, setFirstBookings] = useState(String(offer?.firstBookings ?? 1));
  const [validDays, setValidDays] = useState(
    offer?.validDaysAfterSignup ? String(offer.validDaysAfterSignup) : "",
  );
  const [categoryId, setCategoryId] = useState(offer?.categoryId ?? "");
  const [regionId, setRegionId] = useState(offer?.regionId ?? "");
  const [startsAt, setStartsAt] = useState(toDateTimeLocal(offer?.startsAt));
  const [endsAt, setEndsAt] = useState(toDateTimeLocal(offer?.endsAt));
  const [active, setActive] = useState(offer?.isActive ?? false);

  const checks = {
    discount: kind === "percent" ? inRange(percent, 1, 100, false) : inRange(flatOff, 1, 100000, false),
    maxOff: kind === "flat" || inRange(maxOff, 1, 100000),
    minBooking: inRange(minBooking, 0, 1000000),
    firstBookings: inRange(firstBookings, 1, 10, false) && Number.isInteger(Number(firstBookings)),
    validDays: inRange(validDays, 1, 365),
    dates: !startsAt || !endsAt || new Date(startsAt) < new Date(endsAt),
  };
  const valid = nameEn.trim() !== "" && Object.values(checks).every(Boolean);

  const body: OfferRequest = {
    nameEn,
    nameHi: nameHi.trim() || null,
    discountKind: kind,
    percentOff: kind === "percent" ? Number(percent) : null,
    flatOffPaise: kind === "flat" ? paise(flatOff) : null,
    maxDiscountPaise: kind === "percent" ? paise(maxOff) : null,
    minBookingPaise: paise(minBooking) ?? 0,
    firstBookings: Number(firstBookings),
    validDaysAfterSignup: validDays === "" ? null : Number(validDays),
    categoryId: categoryId || null,
    regionId: regionId || null,
    startsAt: fromDateTimeLocal(startsAt),
    endsAt: fromDateTimeLocal(endsAt),
    isActive: active,
  };

  const groups = [...new Set(categories.map((c) => c.group ?? ""))];

  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (!valid) return;
        void run(
          () =>
            offer
              ? browserApi.PUT("/api/v1/admin/offers/{id}", { params: { path: { id: offer.id } }, body })
              : browserApi.POST("/api/v1/admin/offers", { body }),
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
          hint={t("nameHiHint")}
          value={nameHi}
          maxLength={120}
          onChange={(e) => setNameHi(e.target.value)}
        />
        <Select
          label={t("kind")}
          value={kind}
          onChange={(e) => setKind(e.target.value as "percent" | "flat")}
        >
          <option value="percent">{t("kinds.percent")}</option>
          <option value="flat">{t("kinds.flat")}</option>
        </Select>
        {kind === "percent" ? (
          <Input
            label={t("percentOff")}
            type="number"
            inputMode="numeric"
            min={1}
            max={100}
            required
            value={percent}
            error={percent !== "" && !checks.discount ? t("percentError") : undefined}
            onChange={(e) => setPercent(e.target.value)}
          />
        ) : (
          <Input
            label={t("flatOff")}
            prefix="₹"
            type="number"
            inputMode="numeric"
            min={1}
            required
            value={flatOff}
            error={flatOff !== "" && !checks.discount ? t("amountError") : undefined}
            onChange={(e) => setFlatOff(e.target.value)}
          />
        )}
        {kind === "percent" && (
          <Input
            label={t("maxOff")}
            hint={t("maxOffHint")}
            prefix="₹"
            type="number"
            inputMode="numeric"
            min={1}
            value={maxOff}
            error={!checks.maxOff ? t("amountError") : undefined}
            onChange={(e) => setMaxOff(e.target.value)}
          />
        )}
        <Input
          label={t("minBooking")}
          hint={t("minBookingHint")}
          prefix="₹"
          type="number"
          inputMode="numeric"
          min={0}
          value={minBooking}
          error={!checks.minBooking ? t("amountError") : undefined}
          onChange={(e) => setMinBooking(e.target.value)}
        />
        <Input
          label={t("firstBookings")}
          hint={t("firstBookingsHint")}
          type="number"
          inputMode="numeric"
          min={1}
          max={10}
          required
          value={firstBookings}
          error={!checks.firstBookings ? t("firstBookingsError") : undefined}
          onChange={(e) => setFirstBookings(e.target.value)}
        />
        <Input
          label={t("validDays")}
          hint={t("validDaysHint")}
          type="number"
          inputMode="numeric"
          min={1}
          max={365}
          value={validDays}
          error={!checks.validDays ? t("validDaysError") : undefined}
          onChange={(e) => setValidDays(e.target.value)}
        />
        <Select label={t("category")} value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
          <option value="">{t("allServices")}</option>
          {groups.map((group) =>
            group ? (
              <optgroup key={group} label={group}>
                {categories
                  .filter((c) => c.group === group)
                  .map((c) => (
                    <option key={c.id} value={c.id}>
                      {name(c)}
                    </option>
                  ))}
              </optgroup>
            ) : (
              categories
                .filter((c) => !c.group)
                .map((c) => (
                  <option key={c.id} value={c.id}>
                    {name(c)}
                  </option>
                ))
            ),
          )}
        </Select>
        <Select label={t("city")} value={regionId} onChange={(e) => setRegionId(e.target.value)}>
          <option value="">{t("allCities")}</option>
          {cities.map((c) => (
            <option key={c.id} value={c.id}>
              {name(c)}
            </option>
          ))}
        </Select>
        <Input
          label={t("startsAt")}
          type="datetime-local"
          value={startsAt}
          onChange={(e) => setStartsAt(e.target.value)}
        />
        <Input
          label={t("endsAt")}
          type="datetime-local"
          value={endsAt}
          error={!checks.dates ? t("datesError") : undefined}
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
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={!valid || pending}>
          {offer ? t("save") : t("create")}
        </Button>
        <Button type="button" variant="ghost" onClick={onDone}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
