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
import { LEDGER_METHODS, type LedgerMethod } from "../types/commission";

/**
 * Records money: a payment the professional made to the platform, or a payout the platform made to them. The date is
 * the day the money moved (today by default); India's calendar is used for "today".
 */
export function RecordMoneyForm({
  providerId,
  kind,
  today,
}: {
  providerId: string;
  kind: "payment" | "payout";
  today: string;
}) {
  const t = useTranslations("commission.record");
  const tMethods = useTranslations("commission.methods");
  const tCommon = useTranslations("common");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [amount, setAmount] = useState("");
  const [method, setMethod] = useState<LedgerMethod>("upi");
  const [reference, setReference] = useState("");
  const [paidOn, setPaidOn] = useState(today);
  const [note, setNote] = useState("");
  const paise = Math.round(Number(amount) * 100);

  if (!open) {
    return (
      <Button variant={kind === "payment" ? "primary" : "outline"} size="sm" onClick={() => setOpen(true)}>
        {t(`${kind}.open`)}
      </Button>
    );
  }

  return (
    <form
      className="flex w-full flex-col gap-3 rounded-(--radius-card) border border-border p-3"
      onSubmit={(event) => {
        event.preventDefault();
        const body = {
          amountPaise: paise,
          method,
          reference: reference.trim() || null,
          paidOn,
          note: note.trim() || null,
        };
        void run(
          () =>
            kind === "payment"
              ? browserApi.POST("/api/v1/admin/providers/{id}/commission/payments", {
                  params: { path: { id: providerId } },
                  body,
                })
              : browserApi.POST("/api/v1/admin/providers/{id}/commission/payouts", {
                  params: { path: { id: providerId } },
                  body,
                }),
          {
            onSuccess: () => {
              setOpen(false);
              setAmount("");
              setReference("");
              setNote("");
            },
          },
        );
      }}
    >
      <h3 className="font-semibold">{t(`${kind}.title`)}</h3>
      <div className="grid gap-3 sm:grid-cols-2">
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
        <Select
          label={t("method")}
          value={method}
          onChange={(e) => setMethod(e.target.value as LedgerMethod)}
        >
          {LEDGER_METHODS.map((m) => (
            <option key={m} value={m}>
              {tMethods(m)}
            </option>
          ))}
        </Select>
        <Input
          label={t("reference")}
          hint={t("referenceHint")}
          maxLength={100}
          value={reference}
          onChange={(e) => setReference(e.target.value)}
        />
        <Input
          label={t("paidOn")}
          type="date"
          required
          max={today}
          value={paidOn}
          onChange={(e) => setPaidOn(e.target.value)}
        />
      </div>
      <Textarea
        label={t("note")}
        maxLength={500}
        rows={2}
        value={note}
        onChange={(e) => setNote(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!(paise > 0)}>
          {t(`${kind}.save`)}
        </Button>
        <Button type="button" variant="ghost" disabled={pending} onClick={() => setOpen(false)}>
          {tCommon("cancel")}
        </Button>
      </div>
    </form>
  );
}
