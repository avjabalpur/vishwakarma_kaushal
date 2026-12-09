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

export type BookingAddressOption = { id: string; title: string; detail: string; isDefault: boolean };

/** Choose the address, day and time of day, describe the work, and send the request to the professional. */
export function BookingForm({
  providerServiceId,
  addresses,
  addAddressHref,
}: {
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
  const [slot, setSlot] = useState<TimeSlot>("flexible");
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
                timeSlot: slot,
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
            className="flex cursor-pointer items-start gap-3 rounded-(--radius-control) border border-border bg-surface p-3 has-checked:border-primary has-checked:bg-primary/5 has-focus-visible:ring-2 has-focus-visible:ring-ring"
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
          className="self-start text-sm font-medium text-primary underline-offset-4 hover:underline"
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
        onChange={(e) => setDate(e.target.value)}
        lang={locale}
        className="sm:max-w-xs"
      />

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">{t("book.slot")}</legend>
        <div className="grid gap-2 sm:grid-cols-2">
          {TIME_SLOTS.map((value) => (
            <label
              key={value}
              className="flex min-h-11 cursor-pointer items-center gap-2 rounded-(--radius-control) border border-border bg-surface px-4 text-sm font-medium has-checked:border-primary has-checked:bg-primary/5 has-focus-visible:ring-2 has-focus-visible:ring-ring"
            >
              <input
                type="radio"
                name="booking-slot"
                className="size-4 accent-primary"
                checked={slot === value}
                onChange={() => setSlot(value)}
              />
              {t(`slots.${value}`)}
            </label>
          ))}
        </div>
      </fieldset>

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
        <Button type="submit" size="lg" loading={pending} disabled={!addressId} className="sm:self-start">
          {t("book.submit")}
        </Button>
        <p className="text-sm text-muted-foreground">{t("book.privacy")}</p>
      </div>
    </form>
  );
}
