"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { paiseToRupees, rupeesToPaise } from "../lib/steps";
import type { ProviderProfile } from "../types/onboarding";

/**
 * The professional's one visit charge, for every booking: it pays for the trip, so it does not depend on the service.
 * Empty means free visits. Optionally not charged when the work booked in the same visit costs more than an amount.
 */
export function VisitFeeForm({ profile }: { profile: ProviderProfile }) {
  const t = useTranslations("providerOnboarding.visitFee");
  const tCommon = useTranslations("common");
  const { run, pending, error } = useMutation();
  const [fee, setFee] = useState(paiseToRupees(profile.visitFeePaise));
  const [waivedAbove, setWaivedAbove] = useState(paiseToRupees(profile.visitFeeWaivedAbovePaise));
  const [saved, setSaved] = useState(false);
  const hasFee = fee.trim() !== "";

  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-surface p-4"
      onChange={() => setSaved(false)}
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/me/provider/visit-fee", {
              body: {
                visitFeePaise: hasFee ? rupeesToPaise(fee) : null,
                waivedAbovePaise: hasFee && waivedAbove.trim() !== "" ? rupeesToPaise(waivedAbove) : null,
              },
            }),
          { onSuccess: () => setSaved(true) },
        );
      }}
    >
      <div>
        <h2 className="font-semibold">{t("title")}</h2>
        <p className="text-sm text-muted-foreground">{t("help")}</p>
      </div>
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          label={t("fee")}
          hint={t("feeHint")}
          type="number"
          inputMode="numeric"
          min={1}
          max={100000}
          value={fee}
          onChange={(e) => setFee(e.target.value)}
        />
        <Input
          label={t("waivedAbove")}
          hint={t("waivedAboveHint")}
          type="number"
          inputMode="numeric"
          min={1}
          max={10000000}
          value={waivedAbove}
          disabled={!hasFee}
          onChange={(e) => setWaivedAbove(e.target.value)}
        />
      </div>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      {saved && <FormMessage tone="success">{tCommon("saved")}</FormMessage>}
      <Button type="submit" variant="outline" loading={pending} className="self-start">
        {t("save")}
      </Button>
    </form>
  );
}
