"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

type Kind = "waiver" | "add" | "remove";

/**
 * A correction with a reason the professional sees: forgive an amount (waiver), or add to / take off what they owe
 * (adjustment). Reversing one entry is on the entry itself.
 */
export function CorrectionForm({ providerId }: { providerId: string }) {
  const t = useTranslations("commission.correct");
  const tCommon = useTranslations("common");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [kind, setKind] = useState<Kind>("waiver");
  const [amount, setAmount] = useState("");
  const [reason, setReason] = useState("");
  const paise = Math.round(Number(amount) * 100);

  if (!open) {
    return (
      <Button variant="outline" size="sm" onClick={() => setOpen(true)}>
        {t("open")}
      </Button>
    );
  }

  return (
    <form
      className="flex w-full flex-col gap-3 rounded-(--radius-card) border border-border p-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/admin/providers/{id}/commission/corrections", {
              params: { path: { id: providerId } },
              body: {
                kind: kind === "waiver" ? "waiver" : "adjustment",
                amountPaise: kind === "remove" ? -paise : paise,
                reason: reason.trim(),
                reversesId: null,
              },
            }),
          {
            onSuccess: () => {
              setOpen(false);
              setAmount("");
              setReason("");
            },
          },
        );
      }}
    >
      <h3 className="font-semibold">{t("title")}</h3>
      <div className="grid gap-3 sm:grid-cols-2">
        <Select label={t("kind")} value={kind} onChange={(e) => setKind(e.target.value as Kind)}>
          {(["waiver", "add", "remove"] as const).map((k) => (
            <option key={k} value={k}>
              {t(`kinds.${k}`)}
            </option>
          ))}
        </Select>
        <Input
          label={t("amount")}
          type="number"
          inputMode="decimal"
          min={1}
          step="0.01"
          required
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
        />
      </div>
      <p className="text-sm text-muted-foreground">{t(`help.${kind}`)}</p>
      <Textarea
        label={t("reason")}
        hint={t("reasonHint")}
        required
        minLength={5}
        maxLength={500}
        rows={2}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!(paise > 0) || reason.trim().length < 5}>
          {t("save")}
        </Button>
        <Button type="button" variant="ghost" disabled={pending} onClick={() => setOpen(false)}>
          {tCommon("cancel")}
        </Button>
      </div>
    </form>
  );
}
