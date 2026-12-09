"use client";

import { useTranslations } from "next-intl";
import { useId, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { paiseToRupees, rupeesToPaise } from "../lib/steps";
import type { ProviderProfile } from "../types/onboarding";

/**
 * The professional's visit charge: none, or an amount; and optionally free when the customer books work costing more
 * than a set amount in the same visit. Saves on its own (registration and the panel's Services & prices page).
 */
export function VisitFeeForm({ profile }: { profile: ProviderProfile }) {
  const t = useTranslations("providerOnboarding.visitFee");
  const tCommon = useTranslations("common");
  const name = useId();
  const { run, pending, error } = useMutation();
  const [saved, setSaved] = useState(false);
  const [charges, setCharges] = useState(profile.visitFeePaise != null);
  const [fee, setFee] = useState(paiseToRupees(profile.visitFeePaise));
  const [waives, setWaives] = useState(profile.visitFeeWaivedAbovePaise != null);
  const [waivedAbove, setWaivedAbove] = useState(paiseToRupees(profile.visitFeeWaivedAbovePaise));

  return (
    <form
      className="flex flex-col gap-4"
      onChange={() => setSaved(false)}
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/me/provider/visit-fee", {
              body: {
                visitFeePaise: charges ? rupeesToPaise(fee) : null,
                waivedAbovePaise: charges && waives ? rupeesToPaise(waivedAbove) : null,
              },
            }),
          { onSuccess: () => setSaved(true) },
        );
      }}
    >
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-1 font-semibold">{t("heading")}</legend>
        <p className="mb-1 text-sm text-muted-foreground">{t("help")}</p>
        {([false, true] as const).map((value) => (
          <label
            key={String(value)}
            className="flex min-h-11 cursor-pointer items-start gap-3 rounded-lg border border-border bg-surface p-3 has-checked:border-primary"
          >
            <input
              type="radio"
              name={name}
              checked={charges === value}
              onChange={() => setCharges(value)}
              className="mt-0.5 size-5 accent-primary"
            />
            <span className="font-medium">{value ? t("charge") : t("free")}</span>
          </label>
        ))}
      </fieldset>

      {charges && (
        <div className="flex flex-col gap-4 rounded-lg border border-border bg-background p-4">
          <div className="max-w-xs">
            <Input
              label={t("amount")}
              prefix="₹"
              type="number"
              inputMode="numeric"
              min={1}
              value={fee}
              onChange={(e) => setFee(e.target.value)}
              required
            />
          </div>
          <label className="flex cursor-pointer items-start gap-3 text-sm">
            <input
              type="checkbox"
              checked={waives}
              onChange={(e) => setWaives(e.target.checked)}
              className="mt-0.5 size-5 shrink-0 accent-primary"
            />
            <span>
              <span className="font-medium">{t("waive")}</span>
              <span className="block text-muted-foreground">{t("waiveHelp")}</span>
            </span>
          </label>
          {waives && (
            <div className="max-w-xs">
              <Input
                label={t("waivedAbove")}
                prefix="₹"
                type="number"
                inputMode="numeric"
                min={1}
                value={waivedAbove}
                onChange={(e) => setWaivedAbove(e.target.value)}
                required
              />
            </div>
          )}
        </div>
      )}

      {error && <FormMessage tone="error">{error}</FormMessage>}
      {saved && <FormMessage tone="success">{tCommon("saved")}</FormMessage>}
      <Button type="submit" loading={pending} variant="outline" className="self-start">
        {t("save")}
      </Button>
    </form>
  );
}
