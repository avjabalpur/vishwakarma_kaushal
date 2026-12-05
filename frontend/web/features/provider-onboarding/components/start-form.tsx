"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

/** First step: the name customers will see. Creates the provider profile and a draft application. */
export function StartForm({ defaultName }: { defaultName: string }) {
  const t = useTranslations("providerOnboarding.start");
  const [name, setName] = useState(defaultName);
  const { run, pending, error } = useMutation();

  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(() => browserApi.POST("/api/v1/me/provider/start", { body: { displayName: name.trim() } }));
      }}
    >
      <Input
        label={t("nameLabel")}
        hint={t("nameHint")}
        value={name}
        onChange={(e) => setName(e.target.value)}
        required
        minLength={2}
        maxLength={100}
        autoComplete="name"
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} className="self-start">
        {t("submit")}
      </Button>
    </form>
  );
}
