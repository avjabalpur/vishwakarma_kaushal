"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { cn } from "@/lib/cn";
import { browserApi } from "@/services/api/browser-client";
import {
  FEEDBACK_KINDS,
  MAX_MESSAGE_LENGTH,
  type FeedbackKind,
  type FeedbackSource,
} from "../types/feedback";

/** Tell us what to improve: choose feedback, suggestion or complaint and write a message. */
export function FeedbackForm({ source }: { source: FeedbackSource }) {
  const t = useTranslations("feedback.form");
  const tKind = useTranslations("feedback.kind");
  const { run, pending, error, clearError } = useMutation();
  const [kind, setKind] = useState<FeedbackKind>("suggestion");
  const [message, setMessage] = useState("");
  const [sent, setSent] = useState(false);

  return (
    <form
      className="flex flex-col gap-5"
      onSubmit={(event) => {
        event.preventDefault();
        const text = message.trim();
        if (!text) return;
        void run(() => browserApi.POST("/api/v1/me/feedback", { body: { kind, message: text, source } }), {
          onSuccess: () => {
            setMessage("");
            setSent(true);
          },
        });
      }}
    >
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">{t("kindLegend")}</legend>
        <div className="grid gap-2 sm:grid-cols-3">
          {FEEDBACK_KINDS.map((value) => (
            <label
              key={value}
              className={cn(
                "flex cursor-pointer flex-col gap-1 rounded-(--radius-control) border bg-surface p-3 has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-ring",
                kind === value ? "border-primary ring-1 ring-primary" : "border-border hover:bg-background",
              )}
            >
              <span className="flex items-center gap-2 font-semibold">
                <input
                  type="radio"
                  name="kind"
                  value={value}
                  checked={kind === value}
                  onChange={() => {
                    setKind(value);
                    setSent(false);
                  }}
                  className="size-4 accent-primary"
                />
                {tKind(`${value}.label`)}
              </span>
              <span className="text-sm text-muted-foreground">{tKind(`${value}.hint`)}</span>
            </label>
          ))}
        </div>
      </fieldset>

      <Textarea
        label={t("message")}
        hint={t("messageHint")}
        required
        maxLength={MAX_MESSAGE_LENGTH}
        rows={5}
        value={message}
        onChange={(e) => {
          setMessage(e.target.value);
          setSent(false);
          clearError();
        }}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      {sent && <FormMessage tone="success">{t("sent")}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} disabled={!message.trim()} className="sm:self-start">
        {t("submit")}
      </Button>
    </form>
  );
}
