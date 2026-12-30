"use client";

import { useTranslations } from "next-intl";
import { useState, type ReactNode } from "react";
import { Button } from "@/components/ui/button";

/** A button for an action with serious effects: the first press asks, and only the second button acts. */
export function ConfirmButton({
  children,
  question,
  confirmLabel,
  pending,
  onConfirm,
}: {
  children: ReactNode;
  question: string;
  confirmLabel: string;
  pending: boolean;
  onConfirm: () => Promise<unknown>;
}) {
  const t = useTranslations("common");
  const [asking, setAsking] = useState(false);

  return (
    <div className="flex max-w-md flex-col items-start gap-3">
      <Button
        type="button"
        variant="outline"
        size="sm"
        className="text-danger-strong"
        aria-expanded={asking}
        disabled={pending}
        onClick={() => setAsking((value) => !value)}
      >
        {children}
      </Button>
      {asking && (
        <div
          role="alert"
          className="flex flex-col gap-3 rounded-lg border border-accent/40 bg-accent-soft p-4"
        >
          <p className="text-sm font-medium wrap-anywhere">{question}</p>
          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              size="sm"
              loading={pending}
              onClick={() => void onConfirm().then(() => setAsking(false))}
            >
              {confirmLabel}
            </Button>
            <Button
              type="button"
              size="sm"
              variant="ghost"
              disabled={pending}
              onClick={() => setAsking(false)}
            >
              {t("cancel")}
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}
