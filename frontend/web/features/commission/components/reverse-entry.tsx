"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

/** Reverses one ledger entry (e.g. a commission for a booking refunded after a complaint), with a reason. */
export function ReverseEntry({ providerId, entryId }: { providerId: string; entryId: string }) {
  const t = useTranslations("commission.reverse");
  const tCommon = useTranslations("common");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState("");

  if (!open) {
    return (
      <Button variant="ghost" size="sm" className="self-start" onClick={() => setOpen(true)}>
        {t("open")}
      </Button>
    );
  }

  return (
    <form
      className="mt-1 flex flex-col gap-3 rounded-(--radius-card) border border-border p-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/admin/providers/{id}/commission/corrections", {
              params: { path: { id: providerId } },
              body: { kind: "reversal", amountPaise: 0, reason: reason.trim(), reversesId: entryId },
            }),
          { onSuccess: () => setOpen(false) },
        );
      }}
    >
      <Textarea
        label={t("reason")}
        hint={t("hint")}
        required
        minLength={5}
        maxLength={500}
        rows={2}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" variant="outline" loading={pending} disabled={reason.trim().length < 5}>
          {t("confirm")}
        </Button>
        <Button type="button" variant="ghost" disabled={pending} onClick={() => setOpen(false)}>
          {tCommon("cancel")}
        </Button>
      </div>
    </form>
  );
}
