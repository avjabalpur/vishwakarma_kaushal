"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { usePathname, useRouter } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { browserApi } from "@/services/api/browser-client";

const LANGUAGES = [
  { code: "en", labelKey: "english" },
  { code: "hi", labelKey: "hindi" },
] as const;

type Language = (typeof LANGUAGES)[number]["code"];

/** Display name and preferred language. Choosing another language also switches the site to it. */
export function SettingsForm({
  displayName,
  preferredLocale,
}: {
  displayName: string;
  preferredLocale: string;
}) {
  const t = useTranslations("auth.settings");
  const tCommon = useTranslations("common");
  const locale = useLocale();
  const pathname = usePathname();
  const router = useRouter();
  const { run, pending, error } = useMutation();
  const [name, setName] = useState(displayName);
  const [language, setLanguage] = useState<Language>(preferredLocale === "hi" ? "hi" : "en");
  const [saved, setSaved] = useState(false);

  return (
    <form
      className="flex flex-col gap-6"
      onChange={() => setSaved(false)}
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/me", { body: { displayName: name.trim(), preferredLocale: language } }),
          {
            onSuccess: () => {
              setSaved(true);
              if (language !== locale) router.replace(pathname, { locale: language });
            },
          },
        );
      }}
    >
      <section className="flex flex-col gap-3">
        <div>
          <h2 className="text-lg font-bold">{t("profileTitle")}</h2>
          <p className="text-sm text-muted-foreground">{t("profileHelp")}</p>
        </div>
        <Input
          label={t("displayName")}
          value={name}
          onChange={(e) => setName(e.target.value)}
          required
          minLength={2}
          maxLength={100}
          autoComplete="name"
        />
      </section>

      <fieldset className="flex flex-col gap-3">
        <legend className="mb-3">
          <span className="block text-lg font-bold">{t("languageTitle")}</span>
          <span className="block text-sm text-muted-foreground">{t("languageHelp")}</span>
        </legend>
        <div className="grid gap-3 sm:grid-cols-2">
          {LANGUAGES.map((option) => (
            <label
              key={option.code}
              lang={option.code}
              className={cn(
                "flex min-h-12 cursor-pointer items-center gap-3 rounded-(--radius-control) border px-4 text-sm font-semibold transition-colors has-focus-visible:ring-2 has-focus-visible:ring-ring",
                language === option.code
                  ? "border-primary bg-primary/5"
                  : "border-border hover:bg-background",
              )}
            >
              <input
                type="radio"
                name="language"
                value={option.code}
                checked={language === option.code}
                onChange={() => setLanguage(option.code)}
                className="size-4 accent-(--color-primary)"
              />
              {t(option.labelKey)}
            </label>
          ))}
        </div>
      </fieldset>

      {error && <FormMessage tone="error">{error}</FormMessage>}
      {saved && <FormMessage tone="success">{tCommon("saved")}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} className="self-start">
        {t("save")}
      </Button>
    </form>
  );
}
