"use client";

import { LocateFixed } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { localizedName, type RegionItem } from "@/features/catalog";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { useAfterSave, type AfterSave } from "../hooks/use-after-save";
import type { ProviderProfile } from "../types/onboarding";

const LANGUAGES = ["hi", "en", "mr", "gu", "pa", "bn"] as const;

type Point = { latitude: number; longitude: number };
type LocationState = "idle" | "locating" | "set" | "denied";

/** Name, experience, city (or the browser's GPS point), travel distance and languages. */
export function ProfileForm({
  profile,
  cities,
  afterSave = "nextStep",
}: {
  profile: ProviderProfile;
  cities: RegionItem[];
  afterSave?: AfterSave;
}) {
  const t = useTranslations("providerOnboarding");
  const locale = useLocale();
  const tCommon = useTranslations("common");
  const after = useAfterSave("profile", afterSave);
  const { run, pending, error } = useMutation();

  const [displayName, setDisplayName] = useState(profile.displayName);
  const [businessName, setBusinessName] = useState(profile.businessName ?? "");
  const [bio, setBio] = useState(profile.bio ?? "");
  const [experience, setExperience] = useState(profile.experienceYears?.toString() ?? "");
  const [regionId, setRegionId] = useState(profile.baseRegionId ?? "");
  const [radius, setRadius] = useState(String(profile.serviceRadiusKm));
  const [languages, setLanguages] = useState<string[]>(profile.languages);
  const [point, setPoint] = useState<Point | null>(null);
  const [location, setLocation] = useState<LocationState>("idle");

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

  function toggleLanguage(code: string) {
    setLanguages((current) =>
      current.includes(code) ? current.filter((l) => l !== code) : [...current, code],
    );
  }

  return (
    <form
      onChange={after.markDirty}
      className="flex flex-col gap-5"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/me/provider/profile", {
              body: {
                displayName: displayName.trim(),
                businessName: businessName.trim() || null,
                bio: bio.trim() || null,
                experienceYears: experience === "" ? null : Number(experience),
                baseRegionId: regionId || null,
                latitude: point?.latitude ?? null,
                longitude: point?.longitude ?? null,
                serviceRadiusKm: Number(radius),
                languages,
              },
            }),
          { onSuccess: after.onSuccess },
        );
      }}
    >
      <Input
        label={t("profile.displayName")}
        value={displayName}
        onChange={(e) => setDisplayName(e.target.value)}
        required
        minLength={2}
        maxLength={100}
      />
      <Input
        label={t("profile.businessName")}
        value={businessName}
        onChange={(e) => setBusinessName(e.target.value)}
        maxLength={120}
      />
      <div className="grid gap-5 sm:grid-cols-2">
        <Input
          label={t("profile.experience")}
          type="number"
          inputMode="numeric"
          min={0}
          max={80}
          value={experience}
          onChange={(e) => setExperience(e.target.value)}
        />
        <Input
          label={t("profile.radius")}
          type="number"
          inputMode="numeric"
          min={1}
          max={100}
          value={radius}
          onChange={(e) => setRadius(e.target.value)}
          required
        />
      </div>

      <div className="flex flex-col gap-2">
        <Select
          label={t("profile.city")}
          value={regionId}
          onChange={(e) => setRegionId(e.target.value)}
          required
        >
          <option value="">{t("profile.cityPlaceholder")}</option>
          {cities.map((city) => (
            <option key={city.id} value={city.id}>
              {localizedName(city, locale)}
            </option>
          ))}
        </Select>
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="self-start"
          onClick={locateMe}
          loading={location === "locating"}
        >
          <LocateFixed className="size-4" aria-hidden="true" />
          {location === "locating" ? t("profile.locating") : t("profile.useLocation")}
        </Button>
        <p aria-live="polite" className="text-sm text-muted-foreground">
          {location === "set" && t("profile.locationSaved")}
          {location === "denied" && t("profile.locationDenied")}
        </p>
      </div>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">{t("profile.languages")}</legend>
        <div className="flex flex-wrap gap-2">
          {LANGUAGES.map((code) => (
            <label
              key={code}
              className="flex h-11 cursor-pointer items-center gap-2 rounded-(--radius-control) border border-border bg-surface px-3 text-sm has-checked:border-primary has-checked:bg-primary/5"
            >
              <input
                type="checkbox"
                className="size-4 accent-primary"
                checked={languages.includes(code)}
                onChange={() => toggleLanguage(code)}
              />
              {t(`profile.lang.${code}`)}
            </label>
          ))}
        </div>
      </fieldset>

      <Textarea
        label={t("profile.bio")}
        hint={t("profile.bioHint")}
        value={bio}
        onChange={(e) => setBio(e.target.value)}
        maxLength={1000}
      />

      {error && <FormMessage tone="error">{error}</FormMessage>}
      {after.saved && <FormMessage tone="success">{tCommon("saved")}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} className="self-start">
        {afterSave === "stay" ? t("saveOnly") : t("next")}
      </Button>
    </form>
  );
}
