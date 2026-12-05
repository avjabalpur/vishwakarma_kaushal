"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { useGoToNextStep } from "../hooks/use-go-to-next-step";
import type { CommunityDetails } from "../types/onboarding";

/** Community membership details for the reviewers. Only the sub-community is required. */
export function CommunityForm({ community }: { community: CommunityDetails | null }) {
  const t = useTranslations("providerOnboarding");
  const goNext = useGoToNextStep("community");
  const { run, pending, error } = useMutation();
  const [values, setValues] = useState({
    subCommunity: community?.subCommunity ?? "",
    samajName: community?.samajName ?? "",
    samajCity: community?.samajCity ?? "",
    referenceName: community?.referenceName ?? "",
    referencePhone: community?.referencePhone?.replace(/^\+91/, "") ?? "",
  });
  const set = (key: keyof typeof values) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setValues((v) => ({ ...v, [key]: e.target.value }));

  return (
    <form
      className="flex flex-col gap-5"
      onSubmit={(event) => {
        event.preventDefault();
        const clean = (s: string) => s.trim() || null;
        void run(
          () =>
            browserApi.PUT("/api/v1/me/provider/application/community", {
              body: {
                subCommunity: values.subCommunity.trim(),
                samajName: clean(values.samajName),
                samajCity: clean(values.samajCity),
                referenceName: clean(values.referenceName),
                referencePhone: clean(values.referencePhone),
              },
            }),
          { onSuccess: goNext },
        );
      }}
    >
      <Input
        label={t("community.subCommunity")}
        hint={t("community.subCommunityHint")}
        value={values.subCommunity}
        onChange={set("subCommunity")}
        required
        maxLength={80}
      />
      <div className="grid gap-5 sm:grid-cols-2">
        <Input
          label={t("community.samajName")}
          value={values.samajName}
          onChange={set("samajName")}
          maxLength={120}
        />
        <Input
          label={t("community.samajCity")}
          value={values.samajCity}
          onChange={set("samajCity")}
          maxLength={80}
        />
        <Input
          label={t("community.referenceName")}
          value={values.referenceName}
          onChange={set("referenceName")}
          maxLength={100}
        />
        <Input
          label={t("community.referencePhone")}
          prefix="+91"
          type="tel"
          inputMode="numeric"
          autoComplete="off"
          value={values.referencePhone}
          onChange={set("referencePhone")}
          maxLength={10}
        />
      </div>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} className="self-start">
        {t("next")}
      </Button>
    </form>
  );
}
