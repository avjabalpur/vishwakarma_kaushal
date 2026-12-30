"use client";

import { Camera } from "lucide-react";
import { useTranslations } from "next-intl";
import { useId, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { postWorkUpdate, uploadBookingPhoto } from "../lib/booking-photos";
import { indiaDate } from "../lib/dates";
import { MAX_DAYS_AHEAD, PAYMENT_METHODS, type PaymentMethod, type TimeSlot } from "../types/booking";
import { SlotPicker } from "./slot-picker";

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
  suggestions,
  call,
}: {
  openLabel: string;
  reasonLabel: string;
  confirmLabel: string;
  required: boolean;
  /** Common reasons that fill the box with one tap. */
  suggestions?: string[];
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
      {suggestions && suggestions.length > 0 && (
        <div className="flex flex-wrap gap-2">
          {suggestions.map((text) => (
            <Button key={text} type="button" variant="outline" size="sm" onClick={() => setReason(text)}>
              {text}
            </Button>
          ))}
        </div>
      )}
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

/** The customer accepts or declines the time the professional suggested. */
export function TimeProposalAnswer({ bookingId, endsRequest }: BookingId & { endsRequest: boolean }) {
  const t = useTranslations("bookings.timeProposal");
  const answer = (accept: boolean) =>
    browserApi.POST("/api/v1/bookings/{id}/time-proposal/answer", { ...path(bookingId), body: { accept } });
  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap gap-2">
        <ActionButton label={t("accept")} call={() => answer(true)} />
        <ActionButton label={t("decline")} variant="outline" call={() => answer(false)} />
      </div>
      <p className="text-sm text-muted-foreground">
        {endsRequest ? t("declineEndsRequest") : t("declineKeepsBooking")}
      </p>
    </div>
  );
}

/**
 * The customer confirms the worker the business named, or asks for someone else with an optional reason (a limited
 * number of times per booking).
 */
export function WorkerAnswer({ bookingId, changesLeft }: BookingId & { changesLeft: number }) {
  const t = useTranslations("bookings.worker");
  const { run, pending, error } = useMutation();
  const [asking, setAsking] = useState(false);
  const [note, setNote] = useState("");
  const answer = (confirm: boolean, reason: string | null) =>
    browserApi.POST("/api/v1/bookings/{id}/worker/answer", {
      ...path(bookingId),
      body: { confirm, note: reason },
    });

  if (asking) {
    return (
      <form
        className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
        onSubmit={(event) => {
          event.preventDefault();
          void run(() => answer(false, note.trim() || null));
        }}
      >
        <Textarea
          label={t("changeReason")}
          maxLength={300}
          rows={2}
          value={note}
          onChange={(e) => setNote(e.target.value)}
          autoFocus
        />
        {error && <FormMessage tone="error">{error}</FormMessage>}
        <div className="flex flex-wrap gap-2">
          <Button type="submit" loading={pending}>
            {t("askChange")}
          </Button>
          <Button type="button" variant="ghost" onClick={() => setAsking(false)}>
            {t("back")}
          </Button>
        </div>
      </form>
    );
  }

  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap gap-2">
        <ActionButton label={t("confirm")} call={() => answer(true, null)} />
        {changesLeft > 0 && (
          <Button variant="outline" size="lg" onClick={() => setAsking(true)}>
            {t("askChange")}
          </Button>
        )}
      </div>
      <p className="text-sm text-muted-foreground">
        {changesLeft > 0 ? t("changesLeft", { count: changesLeft }) : t("noChangesLeft")}
      </p>
    </div>
  );
}

/* ---------- professional ---------- */

/**
 * Accept one of the customer's times (full ones cannot be chosen), or decline. The professional can also suggest
 * another time (see ProposeTimeForm).
 */
export function RequestDecision({
  bookingId,
  preferredSlots,
  fullSlots,
}: BookingId & { preferredSlots: TimeSlot[]; fullSlots: TimeSlot[] }) {
  const t = useTranslations("bookings");
  const { run, pending, error } = useMutation();
  const open = preferredSlots.filter((s) => !fullSlots.includes(s));
  const [slot, setSlot] = useState<TimeSlot | null>(open.length === 1 ? open[0] : null);

  return (
    <div className="flex flex-col gap-4">
      {open.length > 0 && (
        <form
          className="flex flex-col gap-3"
          onSubmit={(event) => {
            event.preventDefault();
            if (slot)
              void run(() =>
                browserApi.POST("/api/v1/bookings/{id}/accept", {
                  ...path(bookingId),
                  body: { timeSlot: slot },
                }),
              );
          }}
        >
          <fieldset className="flex flex-col gap-2">
            <legend className="mb-1 text-sm font-medium">{t("actions.chooseSlot")}</legend>
            <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
              {preferredSlots.map((value) => {
                const full = fullSlots.includes(value);
                return (
                  <label
                    key={value}
                    className={
                      full
                        ? "flex min-h-14 cursor-not-allowed items-center gap-2 rounded-(--radius-control) border border-dashed border-border bg-background px-3 text-sm text-muted-foreground"
                        : "flex min-h-14 cursor-pointer items-center gap-2 rounded-(--radius-control) border border-border bg-surface px-3 text-sm font-medium has-checked:border-primary has-checked:bg-primary/5 has-focus-visible:ring-2 has-focus-visible:ring-ring"
                    }
                  >
                    <input
                      type="radio"
                      name={`accept-slot-${bookingId}`}
                      className="size-4 accent-primary"
                      disabled={full}
                      checked={slot === value}
                      onChange={() => setSlot(value)}
                    />
                    <span className="flex flex-col">
                      <span>{t(`slots.${value}`)}</span>
                      {full && <span className="text-xs">{t("slotPicker.states.busy")}</span>}
                    </span>
                  </label>
                );
              })}
            </div>
          </fieldset>
          {error && <FormMessage tone="error">{error}</FormMessage>}
          <Button type="submit" size="lg" loading={pending} disabled={!slot} className="sm:self-start">
            {t("actions.accept")}
          </Button>
        </form>
      )}
      {open.length === 0 && <p className="text-sm font-medium">{t("actions.allFull")}</p>}
      <ReasonAction
        openLabel={t("actions.decline")}
        reasonLabel={t("actions.declineReason")}
        confirmLabel={t("actions.confirmDecline")}
        required={false}
        suggestions={[
          t("actions.declineReasons.busy"),
          t("actions.declineReasons.far"),
          t("actions.declineReasons.notMyWork"),
        ]}
        call={(reason) =>
          browserApi.POST("/api/v1/bookings/{id}/decline", { ...path(bookingId), body: { reason } })
        }
      />
    </div>
  );
}

/**
 * Suggest another date and time: on a request, instead of the customer's times; on an accepted booking, to move it.
 * Only free slots can be chosen. Replaces a suggestion still waiting.
 */
export function ProposeTimeForm({
  bookingId,
  providerId,
  defaultDate,
  openLabel,
}: BookingId & { providerId: string; defaultDate: string; openLabel: string }) {
  const t = useTranslations("bookings.timeProposal");
  const keep = useTranslations("bookings.actions")("keep");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [date, setDate] = useState(defaultDate < indiaDate(0) ? indiaDate(0) : defaultDate);
  const [slots, setSlots] = useState<TimeSlot[]>([]);
  const [note, setNote] = useState("");

  if (!open) {
    return (
      <Button variant="outline" size="lg" onClick={() => setOpen(true)} className="sm:self-start">
        {openLabel}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-4 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        const slot = slots[0];
        if (!slot) return;
        void run(
          () =>
            browserApi.POST("/api/v1/bookings/{id}/time-proposal", {
              ...path(bookingId),
              body: { date, timeSlot: slot, note: note.trim() || null },
            }),
          { onSuccess: () => setOpen(false) },
        );
      }}
    >
      <Input
        type="date"
        label={t("date")}
        required
        value={date}
        min={indiaDate(0)}
        max={indiaDate(MAX_DAYS_AHEAD)}
        onChange={(e) => {
          setDate(e.target.value);
          setSlots([]);
        }}
        className="sm:max-w-xs"
      />
      <SlotPicker
        providerId={providerId}
        date={date}
        selection="one"
        value={slots}
        onChange={setSlots}
        legend={t("slot")}
      />
      <Textarea
        label={t("note")}
        hint={t("noteHint")}
        maxLength={500}
        rows={2}
        value={note}
        onChange={(e) => setNote(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!date || slots.length === 0}>
          {t("send")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {keep}
        </Button>
      </div>
    </form>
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

/** A business starts the work with the 4-digit start code the customer gives the worker at the door. */
export function StartWorkWithCode({ bookingId }: BookingId) {
  const t = useTranslations("bookings.worker");
  const tActions = useTranslations("bookings.actions");
  const { run, pending, error } = useMutation();
  const [code, setCode] = useState("");
  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(() =>
          browserApi.POST("/api/v1/bookings/{id}/start", { ...path(bookingId), body: { code } }),
        );
      }}
    >
      <Input
        label={t("startCode")}
        hint={t("startCodeHint")}
        inputMode="numeric"
        autoComplete="one-time-code"
        pattern="[0-9]{4}"
        maxLength={4}
        required
        value={code}
        onChange={(e) => setCode(e.target.value.replace(/\D/g, ""))}
        className="text-lg tracking-[0.5em] sm:max-w-40"
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button
        type="submit"
        size="lg"
        loading={pending}
        disabled={code.length !== 4}
        className="sm:self-start"
      >
        {tActions("start")}
      </Button>
    </form>
  );
}

/**
 * A business names the worker it will send (name and mobile number), or replaces them before the work starts. The
 * customer then confirms or asks for someone else.
 */
export function AssignWorkerForm({ bookingId, replacing }: BookingId & { replacing: boolean }) {
  const t = useTranslations("bookings.worker");
  const tActions = useTranslations("bookings.actions");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(!replacing);
  const [name, setName] = useState("");
  const [phone, setPhone] = useState("");

  if (!open) {
    return (
      <Button variant="outline" size="lg" onClick={() => setOpen(true)} className="sm:self-start">
        {t("replace")}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/bookings/{id}/worker", {
              ...path(bookingId),
              body: { name: name.trim(), phone: phone.trim() },
            }),
          {
            onSuccess: () => {
              setName("");
              setPhone("");
              if (replacing) setOpen(false);
            },
          },
        );
      }}
    >
      <p className="text-sm text-muted-foreground">{t("assignHint")}</p>
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          label={t("name")}
          required
          minLength={2}
          maxLength={100}
          value={name}
          onChange={(e) => setName(e.target.value)}
          autoComplete="off"
        />
        <Input
          label={t("phone")}
          type="tel"
          inputMode="numeric"
          required
          maxLength={16}
          value={phone}
          onChange={(e) => setPhone(e.target.value)}
          autoComplete="off"
        />
      </div>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={name.trim().length < 2 || phone.trim().length < 10}>
          {t("assign")}
        </Button>
        {replacing && (
          <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
            {tActions("keep")}
          </Button>
        )}
      </div>
    </form>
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

/**
 * A price, in rupees, with whether material is included and a short note. Main: the price of the work, with an
 * optional expected finish date. Extra: more work, added to the agreed price once the customer accepts.
 */
export function QuotationForm({
  bookingId,
  kind,
  revising,
  hint,
}: BookingId & { kind: "main" | "extra"; revising: boolean; hint?: string }) {
  const t = useTranslations("bookings.quotation");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(kind === "main" && !revising);
  const [amount, setAmount] = useState("");
  const [material, setMaterial] = useState(false);
  const [notes, setNotes] = useState("");
  const [finishDate, setFinishDate] = useState("");

  if (!open) {
    return (
      <Button variant="outline" size="lg" onClick={() => setOpen(true)} className="sm:self-start">
        {revising ? t("revise") : t("sendExtra")}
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
                expectedFinishDate: kind === "main" && finishDate ? finishDate : null,
              },
            }),
          {
            onSuccess: () => {
              setAmount("");
              setNotes("");
              setFinishDate("");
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
      {kind === "main" ? (
        <Input
          type="date"
          label={t("finishDate")}
          hint={t("finishDateHint")}
          value={finishDate}
          min={indiaDate(0)}
          max={indiaDate(365)}
          onChange={(e) => setFinishDate(e.target.value)}
          className="sm:max-w-xs"
        />
      ) : (
        <p className="text-sm text-muted-foreground">{t("extraHint")}</p>
      )}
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

/** A short "what was done" note for the customer, with an optional next visit date and up to 3 photos. */
export function WorkUpdateForm({ bookingId }: BookingId) {
  const t = useTranslations("bookings.progress");
  const keep = useTranslations("bookings.actions")("keep");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [note, setNote] = useState("");
  const [nextVisit, setNextVisit] = useState("");
  const [photos, setPhotos] = useState<File[]>([]);
  const photosId = useId();

  if (!open) {
    return (
      <Button variant="outline" size="lg" onClick={() => setOpen(true)} className="sm:self-start">
        {t("post")}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-4 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () => postWorkUpdate(bookingId, { note: note.trim(), nextVisitDate: nextVisit || null, photos }),
          {
            onSuccess: () => {
              setNote("");
              setNextVisit("");
              setPhotos([]);
              setOpen(false);
            },
          },
        );
      }}
    >
      <Textarea
        label={t("note")}
        hint={t("noteHint")}
        required
        maxLength={1000}
        rows={3}
        value={note}
        onChange={(e) => setNote(e.target.value)}
        autoFocus
      />
      <Input
        type="date"
        label={t("nextVisitDate")}
        value={nextVisit}
        min={indiaDate(0)}
        max={indiaDate(365)}
        onChange={(e) => setNextVisit(e.target.value)}
        className="sm:max-w-xs"
      />
      <div className="flex flex-col gap-1.5">
        <label
          htmlFor={photosId}
          className="inline-flex h-11 cursor-pointer items-center gap-2 self-start rounded-(--radius-control) border border-border bg-surface px-4 text-sm font-medium hover:bg-background has-focus-visible:ring-2 has-focus-visible:ring-ring"
        >
          <Camera className="size-4" aria-hidden="true" />
          {t("photos")}
          <input
            id={photosId}
            type="file"
            accept="image/*"
            multiple
            className="sr-only"
            onChange={(e) => setPhotos(Array.from(e.target.files ?? []).slice(0, 3))}
          />
        </label>
        {photos.length > 0 && (
          <span className="text-sm text-muted-foreground">{t("photosChosen", { count: photos.length })}</span>
        )}
      </div>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!note.trim()}>
          {t("send")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {keep}
        </Button>
      </div>
    </form>
  );
}

/** Moves the expected finish date; the reason is shown to the customer. */
export function FinishDateForm({ bookingId, current }: BookingId & { current: string | null }) {
  const t = useTranslations("bookings.progress");
  const keep = useTranslations("bookings.actions")("keep");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [date, setDate] = useState(current ?? "");
  const [reason, setReason] = useState("");

  if (!open) {
    return (
      <Button variant="ghost" size="sm" onClick={() => setOpen(true)} className="self-start">
        {t("changeFinish")}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/bookings/{id}/finish-date", {
              ...path(bookingId),
              body: { date, reason: reason.trim() },
            }),
          { onSuccess: () => setOpen(false) },
        );
      }}
    >
      <Input
        type="date"
        label={t("newFinish")}
        required
        value={date}
        min={indiaDate(0)}
        max={indiaDate(365)}
        onChange={(e) => setDate(e.target.value)}
        className="sm:max-w-xs"
      />
      <Textarea
        label={t("finishReason")}
        required
        maxLength={1000}
        rows={2}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!date || !reason.trim()}>
          {t("saveFinish")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {keep}
        </Button>
      </div>
    </form>
  );
}

/** The professional records money received; the customer then confirms or disputes it. */
export function RecordPaymentForm({
  bookingId,
  leftPaise,
  leftText,
}: BookingId & {
  /** The most that can still be recorded; null while the price is not agreed. */
  leftPaise: number | null;
  leftText: string | null;
}) {
  const t = useTranslations("bookings.payments");
  const keep = useTranslations("bookings.actions")("keep");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [amount, setAmount] = useState("");
  const [method, setMethod] = useState<PaymentMethod>("cash");
  const [note, setNote] = useState("");

  if (!open) {
    return (
      <Button variant="outline" size="lg" onClick={() => setOpen(true)} className="sm:self-start">
        {t("record")}
      </Button>
    );
  }

  const rupees = Number(amount);
  return (
    <form
      className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-background p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/bookings/{id}/payments", {
              ...path(bookingId),
              body: { amountPaise: Math.round(rupees * 100), method, note: note.trim() || null },
            }),
          {
            onSuccess: () => {
              setAmount("");
              setNote("");
              setOpen(false);
            },
          },
        );
      }}
    >
      <Input
        label={t("amount")}
        type="number"
        inputMode="decimal"
        min={1}
        max={leftPaise == null ? 10000000 : leftPaise / 100}
        step={0.01}
        hint={leftText ?? undefined}
        required
        value={amount}
        onChange={(e) => setAmount(e.target.value)}
        className="sm:max-w-xs"
      />
      <Select
        label={t("method")}
        value={method}
        onChange={(e) => setMethod(e.target.value as PaymentMethod)}
        className="sm:max-w-xs"
      >
        {PAYMENT_METHODS.map((value) => (
          <option key={value} value={value}>
            {t(`methods.${value}`)}
          </option>
        ))}
      </Select>
      <Input
        label={t("note")}
        hint={t("noteHint")}
        maxLength={300}
        value={note}
        onChange={(e) => setNote(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!(rupees >= 1)}>
          {t("save")}
        </Button>
        <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
          {keep}
        </Button>
      </div>
    </form>
  );
}

/** The customer confirms or disputes a payment the professional recorded. */
export function PaymentAnswer({ bookingId, paymentId }: BookingId & { paymentId: string }) {
  const t = useTranslations("bookings.payments");
  const answer = (confirm: boolean) =>
    browserApi.POST("/api/v1/bookings/{id}/payments/{paymentId}/answer", {
      params: { path: { id: bookingId, paymentId } },
      body: { confirm },
    });
  return (
    <div className="flex flex-col gap-2">
      <span className="text-sm font-medium">{t("customerAsk")}</span>
      <div className="flex flex-wrap gap-2">
        <ActionButton label={t("confirm")} call={() => answer(true)} />
        <ActionButton label={t("dispute")} variant="outline" call={() => answer(false)} />
      </div>
    </div>
  );
}
