"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

/** Admin: cancels an open booking with a reason that both sides see. */
export function AdminCancelBooking({ bookingId }: { bookingId: string }) {
  const t = useTranslations("bookings.admin.cancel");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState("");

  if (!open) {
    return (
      <Button variant="outline" onClick={() => setOpen(true)} className="self-start">
        {t("open")}
      </Button>
    );
  }

  const valid = reason.trim().length >= 5;
  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/admin/bookings/{id}/cancel", {
              params: { path: { id: bookingId } },
              body: { reason: reason.trim() },
            }),
          { onSuccess: () => setOpen(false) },
        );
      }}
    >
      <Textarea
        label={t("reasonLabel")}
        hint={t("reasonHint")}
        maxLength={500}
        rows={3}
        required
        value={reason}
        onChange={(e) => setReason(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!valid}>
          {t("confirm")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {t("keep")}
        </Button>
      </div>
    </form>
  );
}
