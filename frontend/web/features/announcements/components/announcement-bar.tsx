"use client";

import { ArrowRight, Info, Megaphone, TriangleAlert, X } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { addDismissed } from "../lib/pick-announcement";
import { DISMISSED_COOKIE, type PublicAnnouncement } from "../types/announcement";

const TONE_STYLES = {
  info: "bg-primary text-primary-foreground",
  offer: "bg-accent text-accent-foreground",
  warning: "bg-danger-soft text-danger-strong border-b border-danger/30",
} as const;

const TONE_ICONS = { info: Info, offer: Megaphone, warning: TriangleAlert } as const;

type Tone = keyof typeof TONE_STYLES;

/**
 * A slim announcement banner. Dismissing remembers the id in a cookie (no account needed), so the server leaves it
 * out next time without a flash. In "preview" mode (admin form) dismissing does nothing.
 */
export function AnnouncementBar({
  announcement,
  preview = false,
}: {
  announcement: PublicAnnouncement;
  preview?: boolean;
}) {
  const t = useTranslations("announcements");
  const locale = useLocale();
  const [hidden, setHidden] = useState(false);
  if (hidden) return null;

  const tone: Tone = announcement.tone in TONE_STYLES ? (announcement.tone as Tone) : "info";
  const Icon = TONE_ICONS[tone];
  const hi = locale === "hi";
  const title = hi ? announcement.titleHi : announcement.titleEn;
  const body = hi ? announcement.bodyHi : announcement.bodyEn;
  const linkLabel = (hi ? announcement.linkLabelHi : announcement.linkLabelEn) ?? t("learnMore");

  const dismiss = () => {
    if (!preview) {
      const current = document.cookie
        .split("; ")
        .find((c) => c.startsWith(`${DISMISSED_COOKIE}=`))
        ?.slice(DISMISSED_COOKIE.length + 1);
      const value = addDismissed(current, announcement.id);
      document.cookie = `${DISMISSED_COOKIE}=${value}; path=/; max-age=${60 * 60 * 24 * 180}; samesite=lax`;
    }
    setHidden(true);
  };

  return (
    <aside aria-label={t("label")} className={cn("w-full", TONE_STYLES[tone])}>
      <div className="mx-auto flex w-full max-w-6xl items-start gap-3 px-4 py-2.5 sm:items-center sm:px-6 lg:px-8">
        <Icon className="mt-0.5 size-5 shrink-0 sm:mt-0" aria-hidden="true" />
        <p className="min-w-0 flex-1 text-sm">
          <span className="font-semibold">{title}</span>
          {body && <span className="ms-1.5">{body}</span>}
          {announcement.linkPath && " "}
          {announcement.linkPath && (
            <Link
              href={announcement.linkPath}
              className="tap-area inline-flex items-center gap-1 font-semibold whitespace-nowrap underline underline-offset-2 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
            >
              {linkLabel}
              <ArrowRight className="size-4" aria-hidden="true" />
            </Link>
          )}
        </p>
        {announcement.isDismissible && (
          <button
            type="button"
            onClick={dismiss}
            aria-label={t("dismiss")}
            className="-my-1.5 -me-2 flex size-11 shrink-0 items-center justify-center rounded-full hover:bg-black/10 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
          >
            <X className="size-5" aria-hidden="true" />
          </button>
        )}
      </div>
    </aside>
  );
}
