"use client";

import { X } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { formatBookingDate, indiaDate } from "../lib/dates";
import { MAX_DAYS_AHEAD, MAX_SLOT_CAPACITY } from "../types/booking";

/** How many jobs the professional takes in one 2-hour slot. */
export function SlotCapacityForm({ capacity }: { capacity: number }) {
  const t = useTranslations("bookings.schedule");
  const { run, pending, error } = useMutation();
  const [value, setValue] = useState(capacity);

  return (
    <form
      className="flex flex-col gap-3 sm:flex-row sm:items-end"
      onSubmit={(event) => {
        event.preventDefault();
        void run(() =>
          browserApi.PUT("/api/v1/me/provider/schedule/capacity", { body: { capacity: value } }),
        );
      }}
    >
      <Select
        label={t("capacity")}
        hint={t("capacityHint")}
        value={String(value)}
        onChange={(e) => setValue(Number(e.target.value))}
        className="sm:max-w-xs"
      >
        {Array.from({ length: MAX_SLOT_CAPACITY }, (_, i) => i + 1).map((count) => (
          <option key={count} value={count}>
            {t("capacityOption", { count })}
          </option>
        ))}
      </Select>
      <Button type="submit" variant="outline" loading={pending} disabled={value === capacity}>
        {t("save")}
      </Button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </form>
  );
}

/** Days the professional is away: customers cannot request them. */
export function BlockedDates({ dates }: { dates: { date: string; note?: string | null }[] }) {
  const t = useTranslations("bookings.schedule");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const [date, setDate] = useState("");
  const [note, setNote] = useState("");

  return (
    <div className="flex flex-col gap-4">
      {dates.length === 0 ? (
        <p className="text-sm text-muted-foreground">{t("blockedEmpty")}</p>
      ) : (
        <ul className="flex flex-col gap-2">
          {dates.map((d) => {
            const label = formatBookingDate(d.date, locale);
            return (
              <li
                key={d.date}
                className="flex items-center justify-between gap-3 rounded-(--radius-control) border border-border bg-background px-3 py-2"
              >
                <span className="flex flex-col text-sm">
                  <span className="font-medium">{label}</span>
                  {d.note && <span className="text-muted-foreground">{d.note}</span>}
                </span>
                <Button
                  variant="ghost"
                  size="sm"
                  aria-label={t("unblockLabel", { date: label })}
                  disabled={pending}
                  onClick={() =>
                    void run(() =>
                      browserApi.DELETE("/api/v1/me/provider/schedule/blocked-dates/{date}", {
                        params: { path: { date: d.date } },
                      }),
                    )
                  }
                >
                  <X className="size-4" aria-hidden="true" />
                  {t("unblock")}
                </Button>
              </li>
            );
          })}
        </ul>
      )}
      <form
        className="flex flex-col gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          void run(
            () =>
              browserApi.POST("/api/v1/me/provider/schedule/blocked-dates", {
                body: { date, note: note.trim() || null },
              }),
            {
              onSuccess: () => {
                setDate("");
                setNote("");
              },
            },
          );
        }}
      >
        <div className="grid gap-3 sm:grid-cols-2">
          <Input
            type="date"
            label={t("blockDate")}
            required
            value={date}
            min={indiaDate(0)}
            max={indiaDate(MAX_DAYS_AHEAD)}
            onChange={(e) => setDate(e.target.value)}
          />
          <Input
            label={t("blockNote")}
            hint={t("blockNoteHint")}
            maxLength={200}
            value={note}
            onChange={(e) => setNote(e.target.value)}
          />
        </div>
        {error && <FormMessage tone="error">{error}</FormMessage>}
        <Button type="submit" variant="outline" loading={pending} disabled={!date} className="sm:self-start">
          {t("block")}
        </Button>
      </form>
    </div>
  );
}
