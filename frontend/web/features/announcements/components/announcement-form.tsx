"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { refreshAnnouncements } from "../actions/refresh-announcements";
import {
  ANNOUNCEMENT_AUDIENCES,
  ANNOUNCEMENT_TONES,
  type AdminAnnouncement,
  type AnnouncementCity,
  type AnnouncementRequest,
} from "../types/announcement";
import { AnnouncementBar } from "./announcement-bar";

/** Pages an admin usually links to; anything else is entered as a custom path. */
const LINK_KEYS = {
  "/": "home",
  "/services": "services",
  "/provider/onboarding": "provider_onboarding",
  "/login": "login",
} as const;
const COMMON_LINKS = Object.keys(LINK_KEYS) as (keyof typeof LINK_KEYS)[];
const CUSTOM = "custom";

/** "2026-12-08T09:30:00Z" → "2026-12-08T15:00" in the browser's time zone (datetime-local value). */
function toLocalInput(iso: string | null | undefined): string {
  if (!iso) return "";
  const date = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

const toIso = (local: string): string | null => (local ? new Date(local).toISOString() : null);

/** Create (no announcement) or edit an announcement, with a live preview of the banner. */
export function AnnouncementForm({
  announcement,
  cities,
  onDone,
}: {
  announcement?: AdminAnnouncement;
  cities: AnnouncementCity[];
  onDone: () => void;
}) {
  const t = useTranslations("announcements.admin");
  const locale = useLocale();
  const { run, pending, error } = useMutation();

  const [titleEn, setTitleEn] = useState(announcement?.titleEn ?? "");
  const [titleHi, setTitleHi] = useState(announcement?.titleHi ?? "");
  const [bodyEn, setBodyEn] = useState(announcement?.bodyEn ?? "");
  const [bodyHi, setBodyHi] = useState(announcement?.bodyHi ?? "");
  const initialLink = announcement?.linkPath ?? "";
  const [linkChoice, setLinkChoice] = useState(
    !initialLink ? "" : (COMMON_LINKS as readonly string[]).includes(initialLink) ? initialLink : CUSTOM,
  );
  const [customLink, setCustomLink] = useState(
    initialLink && !(COMMON_LINKS as readonly string[]).includes(initialLink) ? initialLink : "",
  );
  const [linkLabelEn, setLinkLabelEn] = useState(announcement?.linkLabelEn ?? "");
  const [linkLabelHi, setLinkLabelHi] = useState(announcement?.linkLabelHi ?? "");
  const [tone, setTone] = useState(announcement?.tone ?? "info");
  const [audience, setAudience] = useState(announcement?.audience ?? "everyone");
  const [regionId, setRegionId] = useState(announcement?.regionId ?? "");
  const [startsAt, setStartsAt] = useState(toLocalInput(announcement?.startsAt));
  const [endsAt, setEndsAt] = useState(toLocalInput(announcement?.endsAt));
  const [priority, setPriority] = useState(String(announcement?.priority ?? 0));
  const [dismissible, setDismissible] = useState(announcement?.isDismissible ?? true);
  const [active, setActive] = useState(announcement?.isActive ?? true);

  const linkPath = linkChoice === CUSTOM ? customLink.trim() : linkChoice;
  const linkValid =
    !linkPath || (/^\/(?!\/)/.test(linkPath) && !/[\s\\]/.test(linkPath) && linkPath.length <= 200);
  const datesValid = !startsAt || !endsAt || new Date(startsAt) < new Date(endsAt);
  const priorityValid = /^\d+$/.test(priority) && Number(priority) <= 100;
  const valid = titleEn.trim() !== "" && linkValid && datesValid && priorityValid;

  const body: AnnouncementRequest = {
    titleEn,
    titleHi: titleHi || null,
    bodyEn: bodyEn || null,
    bodyHi: bodyHi || null,
    linkPath: linkPath || null,
    linkLabelEn: linkPath ? linkLabelEn || null : null,
    linkLabelHi: linkPath ? linkLabelHi || null : null,
    tone,
    audience,
    regionId: regionId || null,
    startsAt: toIso(startsAt),
    endsAt: toIso(endsAt),
    priority: Number(priority),
    isDismissible: dismissible,
    isActive: active,
  };

  const save = async () => {
    const result = announcement
      ? await browserApi.PUT("/api/v1/admin/announcements/{id}", {
          params: { path: { id: announcement.id } },
          body,
        })
      : await browserApi.POST("/api/v1/admin/announcements", { body });
    if (result.error === undefined) await refreshAnnouncements();
    return result;
  };

  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (valid) void run(save, { onSuccess: onDone });
      }}
    >
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          label={t("titleEn")}
          value={titleEn}
          maxLength={120}
          required
          onChange={(e) => setTitleEn(e.target.value)}
        />
        <Input
          label={t("titleHi")}
          hint={t("hindiOptional")}
          lang="hi"
          value={titleHi}
          maxLength={120}
          onChange={(e) => setTitleHi(e.target.value)}
        />
        <Textarea
          label={t("bodyEn")}
          value={bodyEn}
          maxLength={500}
          rows={2}
          onChange={(e) => setBodyEn(e.target.value)}
        />
        <Textarea
          label={t("bodyHi")}
          lang="hi"
          value={bodyHi}
          maxLength={500}
          rows={2}
          onChange={(e) => setBodyHi(e.target.value)}
        />
        <Select label={t("link")} value={linkChoice} onChange={(e) => setLinkChoice(e.target.value)}>
          <option value="">{t("noLink")}</option>
          {COMMON_LINKS.map((path) => (
            <option key={path} value={path}>
              {t(`links.${LINK_KEYS[path]}`)}
            </option>
          ))}
          <option value={CUSTOM}>{t("customLink")}</option>
        </Select>
        {linkChoice === CUSTOM ? (
          <Input
            label={t("customPath")}
            hint={t("customPathHint")}
            value={customLink}
            maxLength={200}
            required
            error={customLink && !linkValid ? t("customPathError") : undefined}
            onChange={(e) => setCustomLink(e.target.value)}
          />
        ) : (
          <div className="hidden sm:block" />
        )}
        {linkPath && (
          <>
            <Input
              label={t("linkLabelEn")}
              hint={t("linkLabelHint")}
              value={linkLabelEn}
              maxLength={40}
              onChange={(e) => setLinkLabelEn(e.target.value)}
            />
            <Input
              label={t("linkLabelHi")}
              lang="hi"
              value={linkLabelHi}
              maxLength={40}
              onChange={(e) => setLinkLabelHi(e.target.value)}
            />
          </>
        )}
        <Select label={t("tone")} value={tone} onChange={(e) => setTone(e.target.value)}>
          {ANNOUNCEMENT_TONES.map((value) => (
            <option key={value} value={value}>
              {t(`tones.${value}`)}
            </option>
          ))}
        </Select>
        <Select
          label={t("audience")}
          hint={t(`audienceHelp.${audience as (typeof ANNOUNCEMENT_AUDIENCES)[number]}`)}
          value={audience}
          onChange={(e) => setAudience(e.target.value)}
        >
          {ANNOUNCEMENT_AUDIENCES.map((value) => (
            <option key={value} value={value}>
              {t(`audiences.${value}`)}
            </option>
          ))}
        </Select>
        <Select
          label={t("city")}
          hint={t("cityHint")}
          value={regionId}
          onChange={(e) => setRegionId(e.target.value)}
        >
          <option value="">{t("allCities")}</option>
          {cities.map((city) => (
            <option key={city.id} value={city.id}>
              {locale === "hi" ? city.nameHi : city.nameEn}
            </option>
          ))}
        </Select>
        <Input
          label={t("priority")}
          hint={t("priorityHint")}
          type="number"
          inputMode="numeric"
          min={0}
          max={100}
          value={priority}
          required
          onChange={(e) => setPriority(e.target.value)}
        />
        <Input
          label={t("startsAt")}
          hint={t("startsAtHint")}
          type="datetime-local"
          value={startsAt}
          onChange={(e) => setStartsAt(e.target.value)}
        />
        <Input
          label={t("endsAt")}
          hint={t("endsAtHint")}
          type="datetime-local"
          value={endsAt}
          error={!datesValid ? t("datesError") : undefined}
          onChange={(e) => setEndsAt(e.target.value)}
        />
      </div>

      <div className="flex flex-col gap-2">
        <label className="flex min-h-11 cursor-pointer items-center gap-3">
          <input
            type="checkbox"
            className="size-5 accent-primary"
            checked={dismissible}
            onChange={(e) => setDismissible(e.target.checked)}
          />
          <span>{t("dismissible")}</span>
        </label>
        <label className="flex min-h-11 cursor-pointer items-center gap-3">
          <input
            type="checkbox"
            className="size-5 accent-primary"
            checked={active}
            onChange={(e) => setActive(e.target.checked)}
          />
          <span>{t("active")}</span>
        </label>
      </div>

      {titleEn.trim() && (
        <div className="flex flex-col gap-2">
          <p className="text-sm font-semibold">{t("preview")}</p>
          <div className="overflow-hidden rounded-lg border border-border">
            <AnnouncementBar
              key={`${tone}-${dismissible}`}
              preview
              announcement={{
                id: announcement?.id ?? "preview",
                titleEn: titleEn.trim(),
                titleHi: titleHi.trim() || titleEn.trim(),
                bodyEn: bodyEn.trim() || null,
                bodyHi: bodyHi.trim() || bodyEn.trim() || null,
                linkPath: linkValid && linkPath ? linkPath : null,
                linkLabelEn: linkLabelEn.trim() || null,
                linkLabelHi: linkLabelHi.trim() || linkLabelEn.trim() || null,
                tone,
                audience,
                priority: Number(priority) || 0,
                isDismissible: dismissible,
              }}
            />
          </div>
        </div>
      )}

      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={!valid || pending}>
          {announcement ? t("save") : t("create")}
        </Button>
        <Button type="button" variant="ghost" onClick={onDone}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
