"use client";

import { useEffect, useState } from "react";
import { browserApi } from "@/services/api/browser-client";
import { toSlotState, toTimeSlot, type SlotState, type TimeSlot } from "../types/booking";

export type SlotAvailabilityState =
  | { status: "loading" }
  | { status: "error" }
  | { status: "ready"; slots: { slot: TimeSlot; state: SlotState }[] };

/** The professional's slots on one date (yyyy-mm-dd), loaded again whenever the date changes. */
export function useAvailability(providerId: string, date: string): SlotAvailabilityState {
  const [result, setResult] = useState<{ key: string; state: SlotAvailabilityState } | null>(null);
  const key = `${providerId}/${date}`;

  useEffect(() => {
    if (!date) return;
    let cancelled = false;
    browserApi
      .GET("/api/v1/providers/{id}/availability", {
        params: { path: { id: providerId }, query: { from: date, days: 1 } },
      })
      .then(({ data }) => {
        if (cancelled) return;
        const day = data?.[0];
        const state: SlotAvailabilityState = day
          ? {
              status: "ready",
              slots: day.slots.flatMap((s) => {
                const slot = toTimeSlot(s.slot);
                return slot ? [{ slot, state: toSlotState(s.state) }] : [];
              }),
            }
          : { status: "error" };
        setResult({ key, state });
      })
      .catch(() => {
        if (!cancelled) setResult({ key, state: { status: "error" } });
      });
    return () => {
      cancelled = true;
    };
  }, [providerId, date, key]);

  return result?.key === key ? result.state : { status: "loading" };
}
