"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

/** Approve (the switch applies at once) or reject with a reason the professional sees. */
export function AccountTypeRequestDecision({ requestId }: { requestId: string }) {
  const t = useTranslations("admin.accountTypeRequests");
  const { run, pending, error } = useMutation();
  const [rejecting, setRejecting] = useState(false);
  const [reason, setReason] = useState("");
  const decide = (approve: boolean, text: string | null) =>
    run(() =>
      browserApi.POST("/api/v1/admin/account-type-requests/{id}/decision", {
        params: { path: { id: requestId } },
        body: { approve, reason: text },
      }),
    );

  if (rejecting) {
    return (
      <form
        className="flex flex-col gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          void decide(false, reason.trim());
        }}
      >
        <Textarea
          label={t("rejectReason")}
          hint={t("rejectHint")}
          required
          minLength={5}
          maxLength={500}
          rows={2}
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          autoFocus
        />
        {error && <FormMessage tone="error">{error}</FormMessage>}
        <div className="flex flex-wrap gap-2">
          <Button type="submit" variant="outline" loading={pending} disabled={reason.trim().length < 5}>
            {t("reject")}
          </Button>
          <Button type="button" variant="ghost" disabled={pending} onClick={() => setRejecting(false)}>
            {t("back")}
          </Button>
        </div>
      </form>
    );
  }

  return (
    <div className="flex flex-col gap-2">
      <div className="flex flex-wrap gap-2">
        <Button loading={pending} onClick={() => void decide(true, null)}>
          {t("approve")}
        </Button>
        <Button variant="outline" disabled={pending} onClick={() => setRejecting(true)}>
          {t("reject")}
        </Button>
      </div>
      <p className="text-sm text-muted-foreground">{t("approveHint")}</p>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </div>
  );
}
