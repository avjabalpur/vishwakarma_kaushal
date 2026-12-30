"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { localizedName, type RegionItem } from "@/features/catalog";
import { PRIVACY_PATH, TERMS_PATH } from "@/features/legal";
import { useMutation } from "@/hooks/use-mutation";
import { Link, useRouter } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { browserApi } from "@/services/api/browser-client";

const LANGUAGES = ["en", "hi"] as const;
type Language = (typeof LANGUAGES)[number];
const NOT_LISTED = "not-listed";

/**
 * Step 1: name, language, city and the terms. Saving finishes onboarding; the next step is the address (when the
 * city is one we serve) or the welcome screen. Choosing the other language also switches the site to it.
 */
export function AboutForm({
  path,
  cities,
  displayName,
  homeRegionId,
  next,
}: {
  path: string;
  cities: RegionItem[];
  displayName: string;
  homeRegionId: string | null;
  next?: string;
}) {
  const t = useTranslations("customerOnboarding.about");
  const locale = useLocale();
  const router = useRouter();
  const { run, pending, error } = useMutation();
  const [name, setName] = useState(displayName);
  const [language, setLanguage] = useState<Language>(locale === "hi" ? "hi" : "en");
  const [city, setCity] = useState(homeRegionId ?? "");
  const [accepted, setAccepted] = useState(false);

  return (
    <form
      className="flex flex-col gap-6"
      onSubmit={(event) => {
        event.preventDefault();
        const homeRegionId = city === NOT_LISTED ? null : city;
        void run(
          () =>
            browserApi.POST("/api/v1/me/onboarding", {
              body: {
                displayName: name.trim(),
                preferredLocale: language,
                homeRegionId,
                acceptTerms: accepted,
              },
            }),
          {
            onSuccess: () =>
              router.replace(
                {
                  pathname: path,
                  query: {
                    step: homeRegionId ? "address" : "done",
                    ...(homeRegionId && next ? { next } : {}),
                  },
                },
                { locale: language },
              ),
          },
        );
      }}
    >
      <Input
        label={t("name")}
        hint={t("nameHint")}
        value={name}
        onChange={(e) => setName(e.target.value)}
        required
        minLength={2}
        maxLength={100}
        autoComplete="name"
        autoFocus
      />

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">{t("language")}</legend>
        <div className="grid gap-3 sm:grid-cols-2">
          {LANGUAGES.map((code) => (
            <label
              key={code}
              lang={code}
              className={cn(
                "flex min-h-12 cursor-pointer items-center gap-3 rounded-(--radius-control) border px-4 text-sm font-semibold transition-colors has-focus-visible:ring-2 has-focus-visible:ring-ring",
                language === code ? "border-primary bg-primary/5" : "border-border hover:bg-background",
              )}
            >
              <input
                type="radio"
                name="language"
                checked={language === code}
                onChange={() => setLanguage(code)}
                className="size-4 accent-primary"
              />
              {t(`languages.${code}`)}
            </label>
          ))}
        </div>
      </fieldset>

      <Select
        label={t("city")}
        hint={t("cityHint")}
        value={city}
        onChange={(e) => setCity(e.target.value)}
        required
      >
        <option value="">{t("cityPlaceholder")}</option>
        {cities.map((c) => (
          <option key={c.id} value={c.id}>
            {localizedName(c, locale)}
          </option>
        ))}
        <option value={NOT_LISTED}>{t("cityNotListed")}</option>
      </Select>

      <label className="flex cursor-pointer items-start gap-3 text-sm">
        <input
          type="checkbox"
          checked={accepted}
          onChange={(e) => setAccepted(e.target.checked)}
          required
          className="mt-0.5 size-5 shrink-0 accent-primary"
        />
        <span>
          {t.rich("terms", {
            terms: (chunks) => (
              <Link href={TERMS_PATH} target="_blank" className="font-medium text-primary underline">
                {chunks}
              </Link>
            ),
            privacy: (chunks) => (
              <Link href={PRIVACY_PATH} target="_blank" className="font-medium text-primary underline">
                {chunks}
              </Link>
            ),
          })}
        </span>
      </label>

      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} className="self-start">
        {t("continue")}
      </Button>
    </form>
  );
}
