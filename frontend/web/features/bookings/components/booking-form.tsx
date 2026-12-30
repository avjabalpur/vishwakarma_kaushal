"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { Link, useRouter } from "@/i18n/navigation";
import { browserApi } from "@/services/api/browser-client";
import { indiaDate } from "../lib/dates";
import { bookingPath } from "../lib/paths";
import { MAX_DAYS_AHEAD, TIME_SLOTS, type TimeSlot } from "../types/booking";
import { SlotPicker } from "./slot-picker";

export type BookingAddressOption = { id: string; title: string; detail: string; isDefault: boolean };

/**
 * Choose the address, the day and every 2-hour slot that suits the customer (the professional confirms one), describe
 * the work, and send the request to the professional.
 */
export function BookingForm({
  providerId,
  providerServiceId,
  addresses,
  addAddressHref,
}: {
  providerId: string;
  providerServiceId: string;
  addresses: BookingAddressOption[];
  addAddressHref: string;
}) {
  const t = useTranslations("bookings");
  const locale = useLocale();
  const router = useRouter();
  const { run, pending, error } = useMutation();
  const [addressId, setAddressId] = useState(
    addresses.find((a) => a.isDefault)?.id ?? addresses[0]?.id ?? "",
  );
  const [date, setDate] = useState(indiaDate(1));
  const [slots, setSlots] = useState<TimeSlot[]>([]);
  const [note, setNote] = useState("");

  return (
    <form
      className="flex flex-col gap-6"
      onSubmit={(event) => {
        event.preventDefault();
        let createdId: string | undefined;
        void run(
          async () => {
            const result = await browserApi.POST("/api/v1/bookings", {
              body: {
                providerServiceId,
                addressId,
                scheduledDate: date,
                // in day order, as the professional reads them
                preferredSlots: TIME_SLOTS.filter((s) => slots.includes(s)),
                note: note.trim() || null,
              },
            });
            createdId = result.data?.id;
            return result;
          },
          { onSuccess: () => createdId && router.push(bookingPath("customer", createdId)) },
        );
      }}
    >
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">{t("book.address")}</legend>
        {addresses.map((address) => (
          <label
            key={address.id}
            className="flex cursor-pointer items-start gap-3 rounded-(--radius-control) border border-border bg-surface p-3 has-checked:border-primary has-checked:bg-primary/5 has-checked:[--color-muted-foreground:var(--color-muted-strong)] has-focus-visible:ring-2 has-focus-visible:ring-ring"
          >
            <input
              type="radio"
              name="booking-address"
              className="mt-1 size-4 accent-primary"
              checked={addressId === address.id}
              onChange={() => setAddressId(address.id)}
            />
            <span className="flex flex-col text-sm">
              <span className="font-medium">{address.title}</span>
              <span className="text-muted-foreground">{address.detail}</span>
            </span>
          </label>
        ))}
        <Link
          href={addAddressHref}
          className="tap-area self-start text-sm font-medium text-primary underline-offset-4 hover:underline"
        >
          {t("book.addAnother")}
        </Link>
      </fieldset>

      <Input
        type="date"
        label={t("book.date")}
        hint={t("book.dateHint")}
        required
        value={date}
        min={indiaDate(0)}
        max={indiaDate(MAX_DAYS_AHEAD)}
        onChange={(e) => {
          setDate(e.target.value);
          setSlots([]);
        }}
        lang={locale}
        className="sm:max-w-xs"
      />

      <SlotPicker
        providerId={providerId}
        date={date}
        selection="many"
        value={slots}
        onChange={setSlots}
        legend={t("book.slot")}
        hint={t("book.slotHint")}
      />

      <Textarea
        label={t("book.note")}
        hint={t("book.noteHint")}
        value={note}
        maxLength={1000}
        rows={4}
        onChange={(e) => setNote(e.target.value)}
      />
      <p className="text-sm text-muted-foreground">{t("book.photosLater")}</p>

      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-col gap-2">
        <Button
          type="submit"
          size="lg"
          loading={pending}
          disabled={!addressId || slots.length === 0}
          aria-describedby={slots.length === 0 ? "booking-choose-time" : undefined}
          className="sm:self-start"
        >
          {t("book.submit")}
        </Button>
        {slots.length === 0 && (
          <p id="booking-choose-time" className="text-sm font-medium">
            {t("book.chooseTime")}
          </p>
        )}
        <p className="text-sm text-muted-foreground">{t("book.privacy")}</p>
      </div>
    </form>
  );
}
