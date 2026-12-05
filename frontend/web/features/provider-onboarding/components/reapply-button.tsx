"use client";

import { useTranslations } from "next-intl";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

export function ReapplyButton() {
  const t = useTranslations("providerOnboarding.status");
  const { run, pending, error } = useMutation();
  return (
    <div className="flex flex-col gap-2">
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button
        className="self-start"
        loading={pending}
        onClick={() => run(() => browserApi.POST("/api/v1/me/provider/application/reapply"))}
      >
        {t("reapply")}
      </Button>
    </div>
  );
}
