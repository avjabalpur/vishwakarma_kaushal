"use client";

import { Ban, CircleCheck, ImageOff, Trash2 } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { formatPaise } from "@/lib/format-money";
import { browserApi } from "@/services/api/browser-client";
import type { AdminProviderDetail } from "../types/admin";

const fieldClass =
  "border-border bg-surface h-12 rounded-(--radius-control) border px-3 text-base focus-visible:outline-2 focus-visible:outline-ring";

/** Today's date in India as yyyy-mm-dd (the default for "received on" / "sent on"). */
function todayInIndia(): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone: "Asia/Kolkata" }).format(new Date());
}

/** Removes an unsuitable profile photo (asks once to confirm); the professional is told and can upload another. */
export function RemovePhotoButton({ providerId }: { providerId: string }) {
  const t = useTranslations("admin.provider");
  const { run, pending, error } = useMutation();
  const [confirming, setConfirming] = useState(false);

  if (!confirming) {
    return (
      <Button variant="ghost" size="sm" onClick={() => setConfirming(true)}>
        <ImageOff className="size-4" aria-hidden="true" />
        {t("removePhoto")}
      </Button>
    );
  }
  return (
    <span className="flex flex-wrap items-center gap-2">
      <span className="text-sm">{t("removePhotoConfirm")}</span>
      <Button
        variant="outline"
        size="sm"
        loading={pending}
        onClick={() =>
          run(() =>
            browserApi.DELETE("/api/v1/admin/providers/{id}/photo", { params: { path: { id: providerId } } }),
          )
        }
      >
        {t("removePhoto")}
      </Button>
      <Button variant="ghost" size="sm" disabled={pending} onClick={() => setConfirming(false)}>
        {t("cancel")}
      </Button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </span>
  );
}

/** Suspend (with a reason the professional sees) or reactivate. */
export function ProviderStatusActions({ providerId, status }: { providerId: string; status: string }) {
  const t = useTranslations("admin.provider");
  const { run, pending, error } = useMutation();
  const [confirming, setConfirming] = useState(false);
  const [reason, setReason] = useState("");

  if (status === "suspended") {
    return (
      <div className="flex flex-col gap-3">
        {error && <FormMessage tone="error">{error}</FormMessage>}
        <Button
          variant="outline"
          className="self-start"
          loading={pending}
          onClick={() =>
            run(() =>
              browserApi.POST("/api/v1/admin/providers/{id}/reactivate", {
                params: { path: { id: providerId } },
              }),
            )
          }
        >
          <CircleCheck className="size-4" aria-hidden="true" />
          {t("reactivate")}
        </Button>
        <p className="text-sm text-muted-foreground">{t("reactivateHelp")}</p>
      </div>
    );
  }

  if (status !== "approved")
    return <p className="text-sm text-muted-foreground">{t("suspendOnlyApproved")}</p>;

  return (
    <div className="flex flex-col gap-3">
      <p className="text-sm text-muted-foreground">{t("suspendHelp")}</p>
      {confirming ? (
        <form
          className="flex flex-col gap-3"
          onSubmit={(event) => {
            event.preventDefault();
            void run(
              () =>
                browserApi.POST("/api/v1/admin/providers/{id}/suspend", {
                  params: { path: { id: providerId } },
                  body: { reason },
                }),
              { onSuccess: () => setConfirming(false) },
            );
          }}
        >
          <Textarea
            label={t("reason")}
            hint={t("reasonHint")}
            value={reason}
            required
            minLength={5}
            maxLength={500}
            onChange={(e) => setReason(e.target.value)}
          />
          {error && <FormMessage tone="error">{error}</FormMessage>}
          <div className="flex flex-wrap gap-2">
            <Button
              type="submit"
              loading={pending}
              disabled={reason.trim().length < 5}
              className="bg-danger hover:bg-danger/90"
            >
              <Ban className="size-4" aria-hidden="true" />
              {t("confirmSuspend")}
            </Button>
            <Button type="button" variant="ghost" onClick={() => setConfirming(false)}>
              {t("cancel")}
            </Button>
          </div>
        </form>
      ) : (
        <Button
          variant="outline"
          className="self-start text-danger-strong"
          onClick={() => setConfirming(true)}
        >
          <Ban className="size-4" aria-hidden="true" />
          {t("suspend")}
        </Button>
      )}
    </div>
  );
}

/** Joining fee: record it as received (entered by hand: cash, UPI …) or waived, or clear a wrong record. */
export function JoiningFeeForm({
  providerId,
  fee,
}: {
  providerId: string;
  fee: AdminProviderDetail["joiningFee"];
}) {
  const t = useTranslations("admin.provider");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const [editing, setEditing] = useState(!fee);
  const [status, setStatus] = useState<"received" | "waived">(
    (fee?.status as "received" | "waived") ?? "received",
  );
  const [amount, setAmount] = useState(fee?.amountPaise == null ? "" : String(Number(fee.amountPaise) / 100));
  const [method, setMethod] = useState(fee?.method ?? "upi");
  const [reference, setReference] = useState(fee?.reference ?? "");
  const [receivedOn, setReceivedOn] = useState(fee?.receivedOn ?? todayInIndia());
  const [note, setNote] = useState(fee?.note ?? "");

  if (fee && !editing) {
    return (
      <div className="flex flex-col gap-3">
        <p className="text-sm">
          {fee.status === "received"
            ? t("feeReceivedSummary", {
                amount: formatPaise(Number(fee.amountPaise ?? 0), locale),
                method: t(`methods.${fee.method ?? "other"}` as never),
                date: fee.receivedOn ?? "",
              })
            : t("feeWaivedSummary")}
          {fee.reference && (
            <span className="block text-muted-foreground">{t("referenceValue", { ref: fee.reference })}</span>
          )}
          {fee.note && <span className="block text-muted-foreground">{fee.note}</span>}
        </p>
        <p className="text-xs text-muted-foreground">
          {t("recordedBy", { name: fee.recordedByName ?? "—" })}
        </p>
        {error && <FormMessage tone="error">{error}</FormMessage>}
        <div className="flex flex-wrap gap-2">
          <Button size="sm" variant="outline" onClick={() => setEditing(true)}>
            {t("change")}
          </Button>
          <Button
            size="sm"
            variant="ghost"
            className="text-danger-strong"
            loading={pending}
            onClick={() =>
              run(() =>
                browserApi.DELETE("/api/v1/admin/providers/{id}/joining-fee", {
                  params: { path: { id: providerId } },
                }),
              )
            }
          >
            <Trash2 className="size-4" aria-hidden="true" />
            {t("clearRecord")}
          </Button>
        </div>
      </div>
    );
  }

  const rupees = Number(amount);
  const valid = status === "waived" || (amount.trim() !== "" && rupees > 0 && Boolean(receivedOn));

  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (!valid) return;
        void run(
          () =>
            browserApi.PUT("/api/v1/admin/providers/{id}/joining-fee", {
              params: { path: { id: providerId } },
              body:
                status === "received"
                  ? { status, amountPaise: Math.round(rupees * 100), method, reference, receivedOn, note }
                  : { status, note },
            }),
          { onSuccess: () => setEditing(false) },
        );
      }}
    >
      <fieldset className="flex flex-wrap gap-4">
        <legend className="sr-only">{t("feeStatus")}</legend>
        {(["received", "waived"] as const).map((s) => (
          <label key={s} className="flex min-h-11 items-center gap-2 text-sm font-medium">
            <input
              type="radio"
              name="fee-status"
              checked={status === s}
              onChange={() => setStatus(s)}
              className="size-4"
            />
            {t(`fee.${s}`)}
          </label>
        ))}
      </fieldset>
      {status === "received" && (
        <div className="grid gap-3 sm:grid-cols-2">
          <Input
            label={t("amount")}
            prefix="₹"
            type="number"
            min={0.01}
            step="0.01"
            inputMode="decimal"
            required
            value={amount}
            onChange={(e) => setAmount(e.target.value)}
          />
          <label className="flex flex-col gap-1.5 text-sm font-medium">
            {t("method")}
            <select value={method} onChange={(e) => setMethod(e.target.value)} className={fieldClass}>
              {(["upi", "cash", "bank_transfer", "cheque", "other"] as const).map((m) => (
                <option key={m} value={m}>
                  {t(`methods.${m}`)}
                </option>
              ))}
            </select>
          </label>
          <Input
            label={t("reference")}
            hint={t("referenceHint")}
            maxLength={100}
            value={reference}
            onChange={(e) => setReference(e.target.value)}
          />
          <Input
            label={t("receivedOn")}
            type="date"
            required
            max={todayInIndia()}
            value={receivedOn}
            onChange={(e) => setReceivedOn(e.target.value)}
          />
        </div>
      )}
      <Input label={t("note")} maxLength={500} value={note} onChange={(e) => setNote(e.target.value)} />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!valid}>
          {t("saveFee")}
        </Button>
        {fee && (
          <Button type="button" variant="ghost" onClick={() => setEditing(false)}>
            {t("cancel")}
          </Button>
        )}
      </div>
    </form>
  );
}

/** Welcome kit: mark as sent, then delivered; or clear a wrong record. */
export function WelcomeKitForm({
  providerId,
  kit,
}: {
  providerId: string;
  kit: AdminProviderDetail["welcomeKit"];
}) {
  const t = useTranslations("admin.provider");
  const { run, pending, error } = useMutation();
  const [sentOn, setSentOn] = useState(kit?.sentOn ?? todayInIndia());
  const [deliveredOn, setDeliveredOn] = useState(kit?.deliveredOn ?? todayInIndia());
  const [note, setNote] = useState(kit?.note ?? "");

  const save = (status: "sent" | "delivered") =>
    run(() =>
      browserApi.PUT("/api/v1/admin/providers/{id}/welcome-kit", {
        params: { path: { id: providerId } },
        body: status === "sent" ? { status, sentOn, note } : { status, sentOn, deliveredOn, note },
      }),
    );

  return (
    <div className="flex flex-col gap-3">
      {kit && (
        <p className="text-sm">
          {kit.status === "delivered"
            ? t("kitDeliveredSummary", { sent: kit.sentOn, delivered: kit.deliveredOn ?? "" })
            : t("kitSentSummary", { sent: kit.sentOn })}
          <span className="block text-xs text-muted-foreground">
            {t("recordedBy", { name: kit.updatedByName ?? "—" })}
          </span>
        </p>
      )}
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          label={t("sentOn")}
          type="date"
          max={todayInIndia()}
          value={sentOn}
          onChange={(e) => setSentOn(e.target.value)}
        />
        {kit && (
          <Input
            label={t("deliveredOn")}
            type="date"
            min={sentOn}
            max={todayInIndia()}
            value={deliveredOn}
            onChange={(e) => setDeliveredOn(e.target.value)}
          />
        )}
      </div>
      <Input label={t("note")} maxLength={500} value={note} onChange={(e) => setNote(e.target.value)} />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        {kit?.status !== "delivered" && (
          <Button
            size="sm"
            variant={kit ? "outline" : "primary"}
            loading={pending}
            onClick={() => save("sent")}
          >
            {kit ? t("updateSent") : t("markSent")}
          </Button>
        )}
        {kit && (
          <Button size="sm" loading={pending} onClick={() => save("delivered")}>
            {kit.status === "delivered" ? t("updateDelivered") : t("markDelivered")}
          </Button>
        )}
        {kit && (
          <Button
            size="sm"
            variant="ghost"
            className="text-danger-strong"
            loading={pending}
            onClick={() =>
              run(() =>
                browserApi.DELETE("/api/v1/admin/providers/{id}/welcome-kit", {
                  params: { path: { id: providerId } },
                }),
              )
            }
          >
            <Trash2 className="size-4" aria-hidden="true" />
            {t("clearRecord")}
          </Button>
        )}
      </div>
    </div>
  );
}

/**
 * Confirms the professional's PM Vishwakarma certificate after checking the uploaded document (they are then shown
 * first in search with a badge), or removes the confirmation.
 */
export function PmVishwakarmaAction({ providerId, verified }: { providerId: string; verified: boolean }) {
  const t = useTranslations("admin.provider.pm");
  const { run, pending, error } = useMutation();
  return (
    <div className="flex flex-col gap-2">
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button
        variant={verified ? "ghost" : "outline"}
        size="sm"
        className="self-start"
        loading={pending}
        onClick={() =>
          run(() =>
            browserApi.PUT("/api/v1/admin/providers/{id}/pm-vishwakarma", {
              params: { path: { id: providerId } },
              body: { verified: !verified },
            }),
          )
        }
      >
        {verified ? t("remove") : t("confirm")}
      </Button>
    </div>
  );
}
