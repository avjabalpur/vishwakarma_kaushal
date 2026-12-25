"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

const toRupees = (paise: number | string | null | undefined) =>
  paise == null ? "" : String(Number(paise) / 100);
const toPaise = (rupees: string) => (rupees.trim() === "" ? null : Math.round(Number(rupees) * 100));

/**
 * Changes a professional's visit charge directly (empty: free visits), with a reason they see. Their own changes come
 * through Visit charge requests; this is for corrections an admin makes, e.g. after a call.
 */
export function VisitFeeChange({
  providerId,
  visitFeePaise,
  waivedAbovePaise,
}: {
  providerId: string;
  visitFeePaise: number | string | null | undefined;
  waivedAbovePaise: number | string | null | undefined;
}) {
  const t = useTranslations("admin.provider.visitFee");
  const tCommon = useTranslations("common");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [fee, setFee] = useState(toRupees(visitFeePaise));
  const [waiver, setWaiver] = useState(toRupees(waivedAbovePaise));
  const [reason, setReason] = useState("");
  const hasFee = fee.trim() !== "";

  if (!open) {
    return (
      <Button variant="outline" size="sm" className="self-start" onClick={() => setOpen(true)}>
        {t("change")}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border p-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/admin/providers/{id}/visit-fee", {
              params: { path: { id: providerId } },
              body: {
                visitFeePaise: hasFee ? toPaise(fee) : null,
                waivedAbovePaise: hasFee ? toPaise(waiver) : null,
                reason: reason.trim(),
              },
            }),
          { onSuccess: () => setOpen(false) },
        );
      }}
    >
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
          type="number"
          inputMode="numeric"
          min={1}
          value={waiver}
          disabled={!hasFee}
          onChange={(e) => setWaiver(e.target.value)}
        />
      </div>
      <Textarea
        label={t("reason")}
        hint={t("reasonHint")}
        required
        minLength={5}
        maxLength={500}
        rows={2}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
      />
      <p className="text-sm text-muted-foreground">{t("bookingsNote")}</p>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={reason.trim().length < 5}>
          {t("save")}
        </Button>
        <Button type="button" variant="ghost" disabled={pending} onClick={() => setOpen(false)}>
          {tCommon("cancel")}
        </Button>
      </div>
    </form>
  );
}
