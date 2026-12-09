"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { MAX_HIDE_REASON_LENGTH } from "../types/review";

/** Hide a published review (with a reason only admins see) or publish a hidden one again. */
export function ReviewModeration({ reviewId, hidden }: { reviewId: string; hidden: boolean }) {
  const t = useTranslations("reviews.admin");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState("");
  const path = { params: { path: { id: reviewId } } };

  if (hidden) {
    return (
      <div className="flex flex-col gap-2">
        <Button
          variant="outline"
          loading={pending}
          onClick={() => void run(() => browserApi.POST("/api/v1/admin/reviews/{id}/restore", path))}
          className="sm:self-start"
        >
          {t("restore")}
        </Button>
        {error && <FormMessage tone="error">{error}</FormMessage>}
      </div>
    );
  }

  if (!open) {
    return (
      <Button variant="outline" onClick={() => setOpen(true)} className="sm:self-start">
        {t("hide")}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/admin/reviews/{id}/hide", { ...path, body: { reason: reason.trim() } }),
          {
            onSuccess: () => setOpen(false),
          },
        );
      }}
    >
      <Textarea
        label={t("hideReason")}
        required
        maxLength={MAX_HIDE_REASON_LENGTH}
        rows={2}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
        autoFocus
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!reason.trim()}>
          {t("confirmHide")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {t("keep")}
        </Button>
      </div>
    </form>
  );
}
