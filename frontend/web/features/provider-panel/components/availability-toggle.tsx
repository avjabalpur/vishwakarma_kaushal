"use client";

import { useTranslations } from "next-intl";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

/** Pause or resume new work. While paused the provider is hidden from customer search. */
export function AvailabilityToggle({ isAvailable }: { isAvailable: boolean }) {
  const t = useTranslations("providerPanel.availability");
  const { run, pending, error } = useMutation();

  return (
    <div className="flex flex-col gap-2">
      <Button
        variant={isAvailable ? "outline" : "primary"}
        loading={pending}
        className="self-start"
        onClick={() =>
          run(() =>
            browserApi.PUT("/api/v1/me/provider/availability", { body: { isAvailable: !isAvailable } }),
          )
        }
      >
        {isAvailable ? t("pause") : t("resume")}
      </Button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </div>
  );
}
