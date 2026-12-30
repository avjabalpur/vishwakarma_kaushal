"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

const DECISIONS = ["approve", "request_changes", "reject"] as const;
type Decision = (typeof DECISIONS)[number];

/** Start-review button (for submitted applications) and the approve / request changes / reject form. */
export function ReviewActions({ applicationId, status }: { applicationId: string; status: string }) {
  const t = useTranslations("admin.applications");
  const { run, pending, error } = useMutation();
  const [decision, setDecision] = useState<Decision>("approve");
  const [reason, setReason] = useState("");
  const [done, setDone] = useState(false);
  const label: Record<Decision, string> = {
    approve: t("approve"),
    request_changes: t("requestChanges"),
    reject: t("reject"),
  };

  return (
    <div className="flex flex-col gap-4">
      {status === "submitted" && (
        <div className="flex flex-col gap-2 border-b border-border pb-4">
          <p className="text-sm text-muted-foreground">{t("startReviewHelp")}</p>
          <Button
            variant="outline"
            className="self-start"
            loading={pending}
            onClick={() =>
              run(() =>
                browserApi.POST("/api/v1/admin/verification/applications/{id}/start-review", {
                  params: { path: { id: applicationId } },
                }),
              )
            }
          >
            {t("startReview")}
          </Button>
        </div>
      )}
      <form
        className="flex flex-col gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void run(
            () =>
              browserApi.POST("/api/v1/admin/verification/applications/{id}/decision", {
                params: { path: { id: applicationId } },
                body: { decision, reason: reason.trim() || null },
              }),
            { onSuccess: () => setDone(true) },
          );
        }}
      >
        <fieldset className="flex flex-col gap-2">
          <legend className="mb-2 font-semibold">{t("decision")}</legend>
          {DECISIONS.map((value) => (
            <label
              key={value}
              className="flex min-h-11 cursor-pointer items-center gap-3 rounded-lg border border-border px-3 has-checked:border-primary has-checked:bg-primary/5"
            >
              <input
                type="radio"
                name="decision"
                className="size-4 accent-primary"
                checked={decision === value}
                onChange={() => setDecision(value)}
              />
              {label[value]}
            </label>
          ))}
        </fieldset>
        <Textarea
          label={t("reason")}
          hint={t("reasonHint")}
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          required={decision !== "approve"}
          minLength={decision === "approve" ? undefined : 5}
          maxLength={1000}
        />
        {error && <FormMessage tone="error">{error}</FormMessage>}
        {done && <FormMessage tone="success">{t("decided")}</FormMessage>}
        <Button
          type="submit"
          loading={pending}
          variant={decision === "approve" ? "primary" : "outline"}
          className={decision === "reject" ? "self-start text-danger-strong" : "self-start"}
        >
          {t("decide")}: {label[decision]}
        </Button>
      </form>
    </div>
  );
}
