"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { FEEDBACK_STATUSES, MAX_REPLY_LENGTH, type FeedbackStatus } from "../types/feedback";

/** Admin: set the status and answer. The sender is notified; an earlier answer is replaced. */
export function FeedbackResponse({
  feedbackId,
  status,
  hasReply,
}: {
  feedbackId: string;
  status: FeedbackStatus;
  hasReply: boolean;
}) {
  const t = useTranslations("feedback.admin");
  const tStatus = useTranslations("feedback.status");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [nextStatus, setNextStatus] = useState<FeedbackStatus>(status === "open" ? "in_review" : status);
  const [reply, setReply] = useState("");

  if (!open) {
    return (
      <Button variant="outline" onClick={() => setOpen(true)} className="sm:self-start">
        {hasReply ? t("update") : t("respond")}
      </Button>
    );
  }

  const unchanged = nextStatus === status && !reply.trim();
  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/admin/feedback/{id}/respond", {
              params: { path: { id: feedbackId } },
              body: { status: nextStatus, reply: reply.trim() || null },
            }),
          {
            onSuccess: () => {
              setReply("");
              setOpen(false);
            },
          },
        );
      }}
    >
      <Select
        label={t("statusLabel")}
        value={nextStatus}
        onChange={(e) => setNextStatus(e.target.value as FeedbackStatus)}
      >
        {FEEDBACK_STATUSES.map((value) => (
          <option key={value} value={value}>
            {tStatus(value)}
          </option>
        ))}
      </Select>
      <Textarea
        label={t("replyLabel")}
        hint={hasReply ? t("replyReplaces") : t("replyHint")}
        maxLength={MAX_REPLY_LENGTH}
        rows={3}
        value={reply}
        onChange={(e) => setReply(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={unchanged}>
          {t("save")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
