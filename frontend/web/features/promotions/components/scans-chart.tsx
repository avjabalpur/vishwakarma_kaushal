"use client";

import { useFormatter, useTranslations } from "next-intl";
import type { PromoLinkDay } from "../types/promo-link";

/**
 * Scans per day for the last 30 days as a bar sparkline: one hue (primary), thin bars on a shared baseline, a tooltip
 * per bar on hover, and the same numbers as a table for screen readers (hover is never needed to read the data).
 */
export function ScansChart({ days }: { days: PromoLinkDay[] }) {
  const t = useTranslations("promotions.admin.chart");
  const format = useFormatter();
  const max = Math.max(1, ...days.map((d) => Number(d.scans)));
  const total = days.reduce((sum, d) => sum + Number(d.scans), 0);
  const label = (day: string) =>
    format.dateTime(new Date(`${day}T00:00:00`), { day: "numeric", month: "short" });

  return (
    <figure className="flex flex-col gap-2">
      <figcaption className="text-sm font-semibold">{t("title", { total })}</figcaption>
      <div className="flex h-20 items-end gap-0.5 border-b border-border" aria-hidden="true">
        {days.map((d) => {
          const scans = Number(d.scans);
          return (
            <div key={d.day} className="group relative flex h-full flex-1 items-end justify-center">
              <div
                className={
                  scans > 0 ? "w-full max-w-3 rounded-t bg-primary" : "w-full max-w-3 rounded-t bg-border"
                }
                style={{ height: scans > 0 ? `${Math.max(6, (scans / max) * 100)}%` : "2px" }}
              />
              <span className="pointer-events-none absolute bottom-full left-1/2 z-10 mb-1 hidden -translate-x-1/2 rounded-md bg-foreground px-2 py-1 text-xs whitespace-nowrap text-background group-hover:block">
                {t("tooltip", { date: label(d.day), scans })}
              </span>
            </div>
          );
        })}
      </div>
      {days.length > 0 && (
        <div className="flex justify-between text-xs text-muted-foreground" aria-hidden="true">
          <span>{label(days[0].day)}</span>
          <span>{label(days[days.length - 1].day)}</span>
        </div>
      )}
      <table className="sr-only">
        <caption>{t("tableCaption")}</caption>
        <thead>
          <tr>
            <th scope="col">{t("day")}</th>
            <th scope="col">{t("scans")}</th>
          </tr>
        </thead>
        <tbody>
          {days.map((d) => (
            <tr key={d.day}>
              <td>{label(d.day)}</td>
              <td>{Number(d.scans)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </figure>
  );
}
