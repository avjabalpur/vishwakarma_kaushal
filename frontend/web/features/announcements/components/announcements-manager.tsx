"use client";

import { Pencil, Plus } from "lucide-react";
import { useFormatter, useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import type { AdminAnnouncement, AnnouncementCity } from "../types/announcement";
import { AnnouncementForm } from "./announcement-form";

type Status = "live" | "scheduled" | "ended" | "off";

const STATUS_BADGE = { live: "success", scheduled: "accent", ended: "neutral", off: "neutral" } as const;

function statusOf(a: AdminAnnouncement, nowMs: number): Status {
  if (!a.isActive) return "off";
  if (a.startsAt && new Date(a.startsAt).getTime() > nowMs) return "scheduled";
  if (a.endsAt && new Date(a.endsAt).getTime() <= nowMs) return "ended";
  return "live";
}

/**
 * Announcements for the admin panel: what is running, scheduled, ended or switched off, and a form to add or change one.
 * nowMs comes from the server so the status does not change between server and browser rendering.
 */
export function AnnouncementsManager({
  announcements,
  cities,
  nowMs,
}: {
  announcements: AdminAnnouncement[];
  cities: AnnouncementCity[];
  nowMs: number;
}) {
  const t = useTranslations("announcements.admin");
  const [creating, setCreating] = useState(false);

  return (
    <div className="flex flex-col gap-4">
      {creating ? (
        <Card className="p-5 sm:p-6">
          <h2 className="mb-4 text-lg font-bold">{t("newTitle")}</h2>
          <AnnouncementForm cities={cities} onDone={() => setCreating(false)} />
        </Card>
      ) : (
        <div>
          <Button onClick={() => setCreating(true)}>
            <Plus className="size-4" aria-hidden="true" />
            {t("new")}
          </Button>
        </div>
      )}

      {announcements.length === 0 ? (
        <p className="text-muted-foreground">{t("empty")}</p>
      ) : (
        <ul className="flex flex-col gap-3">
          {announcements.map((a) => (
            <li key={a.id}>
              <AnnouncementRow announcement={a} status={statusOf(a, nowMs)} cities={cities} />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function AnnouncementRow({
  announcement: a,
  status,
  cities,
}: {
  announcement: AdminAnnouncement;
  status: Status;
  cities: AnnouncementCity[];
}) {
  const t = useTranslations("announcements.admin");
  const locale = useLocale();
  const format = useFormatter();
  const [editing, setEditing] = useState(false);
  const when = (iso: string) => format.dateTime(new Date(iso), { dateStyle: "medium", timeStyle: "short" });
  const city = a.regionId ? (locale === "hi" ? a.regionNameHi : a.regionNameEn) : t("allCities");
  const title = locale === "hi" && a.titleHi ? a.titleHi : a.titleEn;

  return (
    <Card className="flex flex-col gap-3 p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <span className="flex flex-wrap items-center gap-2 font-semibold">
            {title}
            <Badge variant={STATUS_BADGE[status]}>{t(`status.${status}`)}</Badge>
            {!a.titleHi && <Badge>{t("noHindi")}</Badge>}
          </span>
          <span className="text-sm text-muted-foreground">
            {t(`audiences.${a.audience as "everyone"}`)} · {city} · {t(`tones.${a.tone as "info"}`)} ·{" "}
            {t("priorityShort", { priority: Number(a.priority) })}
          </span>
          <span className="text-xs text-muted-foreground">
            {a.startsAt ? t("from", { date: when(a.startsAt) }) : t("fromNow")}
            {" · "}
            {a.endsAt ? t("until", { date: when(a.endsAt) }) : t("noEnd")}
            {a.linkPath && ` · ${a.linkPath}`}
          </span>
        </div>
        <Button
          variant="ghost"
          size="icon"
          aria-label={t("edit", { title: a.titleEn })}
          aria-expanded={editing}
          onClick={() => setEditing((v) => !v)}
        >
          <Pencil className="size-4" aria-hidden="true" />
        </Button>
      </div>
      {editing && (
        <div className="border-t border-border pt-4">
          <AnnouncementForm announcement={a} cities={cities} onDone={() => setEditing(false)} />
        </div>
      )}
    </Card>
  );
}
