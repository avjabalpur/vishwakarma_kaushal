"use client";

import { LocateFixed } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState, type ReactNode } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { localizedName, type RegionItem } from "@/features/catalog";
import { useMutation } from "@/hooks/use-mutation";
import { useRouter } from "@/i18n/navigation";
import { browserApi } from "@/services/api/browser-client";
import { ADDRESS_LABELS, knownAddressLabel, type AddressLabel } from "../lib/address-label";
import type { Address } from "../types/address";

type Point = { latitude: number; longitude: number };
type LocationState = "idle" | "locating" | "set" | "denied";

/**
 * Add or change a saved address: label, house/flat, street/area, landmark, pincode, city (live cities only) and an
 * optional GPS point. After saving it goes to `nextHref`, if given, and calls `onSaved`. `actions` adds buttons next to Save (e.g. Skip).
 */
export function AddressForm({
  cities,
  address,
  defaultRegionId,
  nextHref,
  onSaved,
  submitLabel,
  actions,
}: {
  cities: RegionItem[];
  address?: Address;
  defaultRegionId?: string | null;
  nextHref?: string;
  onSaved?: () => void;
  submitLabel?: string;
  actions?: ReactNode;
}) {
  const t = useTranslations("addresses.form");
  const locale = useLocale();
  const router = useRouter();
  const { run, pending, error } = useMutation();

  const [label, setLabel] = useState<AddressLabel>(knownAddressLabel(address?.label) ?? "home");
  const [line1, setLine1] = useState(address?.line1 ?? "");
  const [line2, setLine2] = useState(address?.line2 ?? "");
  const [landmark, setLandmark] = useState(address?.landmark ?? "");
  const [pincode, setPincode] = useState(address?.pincode ?? "");
  const [regionId, setRegionId] = useState(address?.regionId ?? defaultRegionId ?? "");
  const [point, setPoint] = useState<Point | null>(
    address?.latitude != null && address.longitude != null
      ? { latitude: Number(address.latitude), longitude: Number(address.longitude) }
      : null,
  );
  const [location, setLocation] = useState<LocationState>(point ? "set" : "idle");

  function locateMe() {
    if (!("geolocation" in navigator)) {
      setLocation("denied");
      return;
    }
    setLocation("locating");
    navigator.geolocation.getCurrentPosition(
      (position) => {
        setPoint({ latitude: position.coords.latitude, longitude: position.coords.longitude });
        setLocation("set");
      },
      () => setLocation("denied"),
      { enableHighAccuracy: true, timeout: 15000 },
    );
  }

  return (
    <form
      className="flex flex-col gap-5"
      onSubmit={(event) => {
        event.preventDefault();
        const body = {
          label,
          line1: line1.trim(),
          line2: line2.trim() || null,
          landmark: landmark.trim() || null,
          // no field for it here: kept as it was saved
          locality: address?.locality ?? null,
          pincode: pincode.trim(),
          regionId: regionId || null,
          latitude: point?.latitude ?? null,
          longitude: point?.longitude ?? null,
          isDefault: address?.isDefault ?? false,
        };
        void run(
          () =>
            address
              ? browserApi.PUT("/api/v1/me/addresses/{id}", { params: { path: { id: address.id } }, body })
              : browserApi.POST("/api/v1/me/addresses", { body }),
          {
            onSuccess: () => {
              onSaved?.();
              if (nextHref) router.push(nextHref);
            },
          },
        );
      }}
    >
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">{t("label")}</legend>
        <div className="flex flex-wrap gap-2">
          {ADDRESS_LABELS.map((value) => (
            <label
              key={value}
              className="flex h-11 cursor-pointer items-center gap-2 rounded-(--radius-control) border border-border bg-surface px-4 text-sm font-medium has-checked:border-primary has-checked:bg-primary/5 has-focus-visible:ring-2 has-focus-visible:ring-ring"
            >
              <input
                type="radio"
                name="address-label"
                className="size-4 accent-primary"
                checked={label === value}
                onChange={() => setLabel(value)}
              />
              {t(`labels.${value}`)}
            </label>
          ))}
        </div>
      </fieldset>

      <Input
        label={t("line1")}
        hint={t("line1Hint")}
        value={line1}
        onChange={(e) => setLine1(e.target.value)}
        required
        maxLength={200}
        autoComplete="address-line1"
      />
      <Input
        label={t("line2")}
        value={line2}
        onChange={(e) => setLine2(e.target.value)}
        maxLength={200}
        autoComplete="address-line2"
      />
      <Input
        label={t("landmark")}
        value={landmark}
        onChange={(e) => setLandmark(e.target.value)}
        maxLength={120}
      />
      <div className="grid gap-5 sm:grid-cols-2">
        <Select label={t("city")} value={regionId} onChange={(e) => setRegionId(e.target.value)} required>
          <option value="">{t("cityPlaceholder")}</option>
          {cities.map((city) => (
            <option key={city.id} value={city.id}>
              {localizedName(city, locale)}
            </option>
          ))}
        </Select>
        <Input
          label={t("pincode")}
          value={pincode}
          onChange={(e) => setPincode(e.target.value.replace(/\D/g, ""))}
          required
          inputMode="numeric"
          pattern="[1-9][0-9]{5}"
          maxLength={6}
          autoComplete="postal-code"
        />
      </div>

      <div className="flex flex-col gap-2">
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="self-start"
          onClick={locateMe}
          loading={location === "locating"}
        >
          <LocateFixed className="size-4" aria-hidden="true" />
          {location === "locating" ? t("locating") : t("useLocation")}
        </Button>
        <p aria-live="polite" className="text-sm text-muted-foreground">
          {location === "idle" && t("locationHelp")}
          {location === "set" && t("locationSaved")}
          {location === "denied" && t("locationDenied")}
        </p>
      </div>

      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap items-center gap-3">
        <Button type="submit" size="lg" loading={pending}>
          {submitLabel ?? t("save")}
        </Button>
        {actions}
      </div>
    </form>
  );
}
