"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { MAX_NOTE_LENGTH } from "../types/complaint";

type Next = "in_review" | "resolved" | "rejected";

/** Admin: take a complaint into review, or close it (resolved or rejected) with a note the customer sees. */
export function ComplaintResponse({ complaintId, status }: { complaintId: string; status: string }) {
  const t = useTranslations("complaints.admin");
  const tStatus = useTranslations("complaints.status");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [next, setNext] = useState<Next>(status === "open" ? "in_review" : "resolved");
  const [note, setNote] = useState("");

  if (!open) {
    return (
      <Button variant="outline" onClick={() => setOpen(true)} className="sm:self-start">
        {t("respond")}
      </Button>
    );
  }

  const closing = next !== "in_review";
  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/admin/complaints/{id}/respond", {
              params: { path: { id: complaintId } },
              body: { status: next, note: note.trim() || null },
            }),
          { onSuccess: () => setOpen(false) },
        );
      }}
    >
      <Select label={t("statusLabel")} value={next} onChange={(e) => setNext(e.target.value as Next)}>
        {(status === "open"
          ? (["in_review", "resolved", "rejected"] as const)
          : (["resolved", "rejected"] as const)
        ).map((value) => (
          <option key={value} value={value}>
            {tStatus(value)}
          </option>
        ))}
      </Select>
      <Textarea
        label={t("noteLabel")}
        hint={closing ? t("noteRequired") : t("noteOptional")}
        maxLength={MAX_NOTE_LENGTH}
        rows={3}
        required={closing}
        value={note}
        onChange={(e) => setNote(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={closing && !note.trim()}>
          {t("save")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
