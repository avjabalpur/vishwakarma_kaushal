"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

type Action = { kind: "cancel-referral"; id: string } | { kind: "pay" | "cancel-reward"; id: string };

/** One action with its note: cancel a pending referral, mark a cash reward paid, or cancel a reward. */
export function ReferralAction({ action, label }: { action: Action; label: string }) {
  const t = useTranslations("referrals.admin.actions");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [note, setNote] = useState("");
  const needsReason = action.kind !== "pay";
  const valid = needsReason ? note.trim().length >= 5 : note.trim().length <= 500;

  if (!open) {
    return (
      <Button size="sm" variant={action.kind === "pay" ? "outline" : "ghost"} onClick={() => setOpen(true)}>
        {label}
      </Button>
    );
  }

  const submit = () =>
    run(
      () =>
        action.kind === "cancel-referral"
          ? browserApi.POST("/api/v1/admin/referrals/{id}/cancel", {
              params: { path: { id: action.id } },
              body: { reason: note.trim() },
            })
          : browserApi.POST("/api/v1/admin/referral-rewards/{id}/settle", {
              params: { path: { id: action.id } },
              body: { action: action.kind === "pay" ? "paid" : "cancelled", note: note.trim() || null },
            }),
      { onSuccess: () => setOpen(false) },
    );

  return (
    <form
      className="flex w-full flex-col gap-2 rounded-lg bg-background p-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (valid) void submit();
      }}
    >
      <Input
        label={needsReason ? t("reason") : t("paidNote")}
        hint={needsReason ? t("reasonHint") : t("paidNoteHint")}
        value={note}
        maxLength={500}
        required={needsReason}
        autoFocus
        onChange={(e) => setNote(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button
          type="submit"
          size="sm"
          variant={action.kind === "pay" ? "primary" : "outline"}
          disabled={!valid || pending}
        >
          {label}
        </Button>
        <Button type="button" size="sm" variant="ghost" onClick={() => setOpen(false)}>
          {t("back")}
        </Button>
      </div>
    </form>
  );
}
