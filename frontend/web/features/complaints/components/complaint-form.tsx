"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { COMPLAINT_REASONS, MAX_DESCRIPTION_LENGTH, type ComplaintReason } from "../types/complaint";

/** Customer: report a problem with this booking. Opens from a button so the booking page stays calm. */
export function ComplaintForm({ bookingId }: { bookingId: string }) {
  const t = useTranslations("complaints");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState<ComplaintReason | "">("");
  const [description, setDescription] = useState("");

  if (!open) {
    return (
      <Button variant="outline" onClick={() => setOpen(true)} className="self-start">
        {t("form.open")}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (!reason) return;
        void run(
          () =>
            browserApi.POST("/api/v1/bookings/{bookingId}/complaints", {
              params: { path: { bookingId } },
              body: { reason, description: description.trim() },
            }),
          {
            onSuccess: () => {
              setOpen(false);
              setReason("");
              setDescription("");
            },
          },
        );
      }}
    >
      <Select
        label={t("form.reasonLabel")}
        value={reason}
        required
        onChange={(e) => setReason(e.target.value as ComplaintReason | "")}
      >
        <option value="">{t("form.choose")}</option>
        {COMPLAINT_REASONS.map((value) => (
          <option key={value} value={value}>
            {t(`reasons.${value}`)}
          </option>
        ))}
      </Select>
      <Textarea
        label={t("form.descriptionLabel")}
        hint={t("form.descriptionHint")}
        maxLength={MAX_DESCRIPTION_LENGTH}
        rows={4}
        required
        value={description}
        onChange={(e) => setDescription(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!reason || !description.trim()}>
          {t("form.send")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {t("form.cancel")}
        </Button>
      </div>
    </form>
  );
}
