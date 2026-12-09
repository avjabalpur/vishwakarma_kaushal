"use client";

import { Camera } from "lucide-react";
import { useTranslations } from "next-intl";
import { useId, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { uploadBookingPhoto } from "../lib/booking-photos";

type BookingId = { bookingId: string };
const path = (id: string) => ({ params: { path: { id } } });

/** One action button that calls the API and refreshes the booking. */
function ActionButton({
  label,
  call,
  variant = "primary",
}: {
  label: string;
  call: () => Promise<{ error?: unknown }>;
  variant?: "primary" | "outline" | "accent";
}) {
  const { run, pending, error } = useMutation();
  return (
    <div className="flex flex-col gap-2">
      <Button
        variant={variant}
        size="lg"
        loading={pending}
        onClick={() => void run(call)}
        className="sm:self-start"
      >
        {label}
      </Button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </div>
  );
}

/** A button that opens a short reason form before a cancel or decline. */
function ReasonAction({
  openLabel,
  reasonLabel,
  confirmLabel,
  required,
  call,
}: {
  openLabel: string;
  reasonLabel: string;
  confirmLabel: string;
  required: boolean;
  call: (reason: string | null) => Promise<{ error?: unknown }>;
}) {
  const t = useTranslations("bookings.actions");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState("");

  if (!open) {
    return (
      <Button variant="outline" size="lg" onClick={() => setOpen(true)} className="sm:self-start">
        {openLabel}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(() => call(reason.trim() || null));
      }}
    >
      <Textarea
        label={reasonLabel}
        required={required}
        maxLength={500}
        rows={3}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
        autoFocus
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" variant="primary" loading={pending} disabled={required && !reason.trim()}>
          {confirmLabel}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {t("keep")}
        </Button>
      </div>
    </form>
  );
}

/** Adds a photo to the booking from the camera or gallery (shrunk before upload). */
export function AddBookingPhoto({
  bookingId,
  kind,
  label,
}: BookingId & { kind?: "before" | "after"; label: string }) {
  const t = useTranslations("bookings.actions");
  const inputId = useId();
  const { run, pending, error } = useMutation();
  return (
    <div className="flex flex-col gap-1.5">
      <label
        htmlFor={inputId}
        className="inline-flex h-11 cursor-pointer items-center gap-2 self-start rounded-(--radius-control) border border-border bg-surface px-4 text-sm font-medium hover:bg-background has-focus-visible:ring-2 has-focus-visible:ring-ring"
      >
        <Camera className="size-4" aria-hidden="true" />
        {pending ? t("uploading") : label}
        <input
          id={inputId}
          type="file"
          accept="image/*"
          className="sr-only"
          disabled={pending}
          onChange={(event) => {
            const file = event.target.files?.[0];
            event.target.value = "";
            if (file) void run(() => uploadBookingPhoto(bookingId, file, kind));
          }}
        />
      </label>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </div>
  );
}

/* ---------- customer ---------- */

export function CustomerCancel({ bookingId }: BookingId) {
  const t = useTranslations("bookings.actions");
  return (
    <ReasonAction
      openLabel={t("cancel")}
      reasonLabel={t("cancelReason")}
      confirmLabel={t("confirmCancel")}
      required
      call={(reason) =>
        browserApi.POST("/api/v1/bookings/{id}/cancel", { ...path(bookingId), body: { reason } })
      }
    />
  );
}

export function QuotationAnswer({ bookingId }: BookingId) {
  const t = useTranslations("bookings.quotation");
  const answer = (accept: boolean) =>
    browserApi.POST("/api/v1/bookings/{id}/quotation/answer", { ...path(bookingId), body: { accept } });
  return (
    <div className="flex flex-col gap-3">
      <p className="font-medium">{t("customerAsk")}</p>
      <div className="flex flex-wrap gap-2">
        <ActionButton label={t("accept")} call={() => answer(true)} />
        <ActionButton label={t("decline")} variant="outline" call={() => answer(false)} />
      </div>
      <p className="text-sm text-muted-foreground">{t("declineHint")}</p>
    </div>
  );
}

/* ---------- professional ---------- */

export function RequestDecision({ bookingId }: BookingId) {
  const t = useTranslations("bookings.actions");
  return (
    <div className="flex flex-col gap-3 sm:flex-row sm:items-start">
      <ActionButton
        label={t("accept")}
        call={() => browserApi.POST("/api/v1/bookings/{id}/accept", path(bookingId))}
      />
      <ReasonAction
        openLabel={t("decline")}
        reasonLabel={t("declineReason")}
        confirmLabel={t("confirmDecline")}
        required={false}
        call={(reason) =>
          browserApi.POST("/api/v1/bookings/{id}/decline", { ...path(bookingId), body: { reason } })
        }
      />
    </div>
  );
}

export function StartWork({ bookingId }: BookingId) {
  const t = useTranslations("bookings.actions");
  return (
    <ActionButton
      label={t("start")}
      call={() => browserApi.POST("/api/v1/bookings/{id}/start", path(bookingId))}
    />
  );
}

export function ProviderCancel({ bookingId }: BookingId) {
  const t = useTranslations("bookings.actions");
  return (
    <ReasonAction
      openLabel={t("cancel")}
      reasonLabel={t("cancelReason")}
      confirmLabel={t("confirmCancel")}
      required
      call={(reason) =>
        browserApi.POST("/api/v1/bookings/{id}/provider-cancel", { ...path(bookingId), body: { reason } })
      }
    />
  );
}

/** The price of the work, in rupees, with whether material is included and a short note. */
export function QuotationForm({
  bookingId,
  revising,
  hint,
}: BookingId & { revising: boolean; hint?: string }) {
  const t = useTranslations("bookings.quotation");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(!revising);
  const [amount, setAmount] = useState("");
  const [material, setMaterial] = useState(false);
  const [notes, setNotes] = useState("");

  if (!open) {
    return (
      <Button variant="outline" size="lg" onClick={() => setOpen(true)} className="sm:self-start">
        {t("revise")}
      </Button>
    );
  }

  const rupees = Number(amount);
  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/bookings/{id}/quotation", {
              ...path(bookingId),
              body: {
                amountPaise: Math.round(rupees * 100),
                includesMaterial: material,
                notes: notes.trim() || null,
              },
            }),
          {
            onSuccess: () => {
              setAmount("");
              setNotes("");
              setOpen(false);
            },
          },
        );
      }}
    >
      <Input
        label={t("amount")}
        type="number"
        inputMode="numeric"
        min={1}
        max={10000000}
        step={1}
        required
        value={amount}
        onChange={(e) => setAmount(e.target.value)}
        hint={hint}
        className="sm:max-w-xs"
      />
      <label className="flex min-h-11 items-center gap-3 text-sm font-medium">
        <input
          type="checkbox"
          className="size-5 accent-primary"
          checked={material}
          onChange={(e) => setMaterial(e.target.checked)}
        />
        {t("includesMaterial")}
      </label>
      <Textarea
        label={t("notes")}
        hint={t("notesHint")}
        maxLength={1000}
        rows={3}
        value={notes}
        onChange={(e) => setNotes(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} disabled={!(rupees >= 1)} className="sm:self-start">
        {t("send")}
      </Button>
    </form>
  );
}

/** Finishes the work with the 4-digit code the customer reads out. */
export function CompleteWork({ bookingId, note }: BookingId & { note?: string }) {
  const t = useTranslations("bookings.actions");
  const { run, pending, error } = useMutation();
  const [code, setCode] = useState("");
  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(() =>
          browserApi.POST("/api/v1/bookings/{id}/complete", { ...path(bookingId), body: { code } }),
        );
      }}
    >
      <Input
        label={t("completeCode")}
        hint={t("completeHint")}
        inputMode="numeric"
        autoComplete="one-time-code"
        pattern="[0-9]{4}"
        maxLength={4}
        required
        value={code}
        onChange={(e) => setCode(e.target.value.replace(/\D/g, ""))}
        className="text-lg tracking-[0.5em] sm:max-w-40"
      />
      {note && <p className="text-sm text-muted-foreground">{note}</p>}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button
        type="submit"
        size="lg"
        loading={pending}
        disabled={code.length !== 4}
        className="sm:self-start"
      >
        {t("complete")}
      </Button>
    </form>
  );
}
