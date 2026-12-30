"use client";

import { useTranslations } from "next-intl";
import { useId } from "react";
import { useAvailability } from "../hooks/use-availability";
import type { TimeSlot } from "../types/booking";

/**
 * The professional's 2-hour slots on one date, loaded from the API. Busy (full), blocked (away) and past slots are
 * shown but cannot be chosen. selection "many": checkboxes (every slot that suits the customer); "one": radios.
 */
export function SlotPicker({
  providerId,
  date,
  selection,
  value,
  onChange,
  legend,
  hint,
}: {
  providerId: string;
  date: string;
  selection: "many" | "one";
  value: TimeSlot[];
  onChange: (slots: TimeSlot[]) => void;
  legend: string;
  hint?: string;
}) {
  const t = useTranslations("bookings");
  const availability = useAvailability(providerId, date);
  const id = useId();
  const hintId = `${id}-hint`;

  return (
    <fieldset className="flex flex-col gap-2" aria-describedby={hint ? hintId : undefined}>
      <legend className="mb-1 text-sm font-medium">{legend}</legend>
      {hint && (
        <p id={hintId} className="mb-1 text-sm text-muted-foreground">
          {hint}
        </p>
      )}
      {availability.status === "loading" && (
        <p className="text-sm text-muted-foreground" role="status">
          {t("slotPicker.loading")}
        </p>
      )}
      {availability.status === "error" && (
        <p className="text-sm text-danger-strong" role="alert">
          {t("slotPicker.error")}
        </p>
      )}
      {availability.status === "ready" && (
        <>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
            {availability.slots.map(({ slot, state }) => {
              const free = state === "available";
              const checked = value.includes(slot);
              return (
                <label
                  key={slot}
                  className={
                    free
                      ? "flex min-h-14 cursor-pointer items-center gap-2 rounded-(--radius-control) border border-border bg-surface px-3 text-sm font-medium has-checked:border-primary has-checked:bg-primary/5 has-focus-visible:ring-2 has-focus-visible:ring-ring"
                      : "flex min-h-14 cursor-not-allowed items-center gap-2 rounded-(--radius-control) border border-dashed border-border bg-background px-3 text-sm text-muted-foreground"
                  }
                >
                  <input
                    type={selection === "many" ? "checkbox" : "radio"}
                    name={`${id}-slot`}
                    className="size-4 accent-primary"
                    disabled={!free}
                    checked={free && checked}
                    onChange={(e) => {
                      if (selection === "one") onChange([slot]);
                      else onChange(e.target.checked ? [...value, slot] : value.filter((s) => s !== slot));
                    }}
                  />
                  <span className="flex flex-col">
                    <span className={free ? undefined : "line-through"}>{t(`slots.${slot}`)}</span>
                    {!free && <span className="text-xs no-underline">{t(`slotPicker.states.${state}`)}</span>}
                  </span>
                </label>
              );
            })}
          </div>
          {availability.slots.every((s) => s.state !== "available") && (
            <p className="text-sm font-medium text-danger-strong">{t("slotPicker.noneFree")}</p>
          )}
        </>
      )}
    </fieldset>
  );
}
