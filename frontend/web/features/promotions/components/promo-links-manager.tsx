"use client";

import { BarChart3, Pencil, Plus, QrCode } from "lucide-react";
import { useFormatter, useTranslations } from "next-intl";
import { useEffect, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { cn } from "@/lib/cn";
import { browserApi } from "@/services/api/browser-client";
import { SCAN_PATH, type AdminPromoLink, type PromoLinkDay } from "../types/promo-link";
import { PromoLinkForm, type PromoTrade } from "./promo-link-form";
import { QrCodeCard } from "./qr-code-card";
import { ScansChart } from "./scans-chart";

type Status = "live" | "scheduled" | "ended" | "paused";
type Panel = "qr" | "scans" | "edit" | null;

const STATUS_BADGE = { live: "success", scheduled: "accent", ended: "neutral", paused: "neutral" } as const;

function statusOf(link: AdminPromoLink, nowMs: number): Status {
  if (!link.isActive) return "paused";
  if (link.startsAt && new Date(link.startsAt).getTime() > nowMs) return "scheduled";
  if (link.endsAt && new Date(link.endsAt).getTime() <= nowMs) return "ended";
  return "live";
}

/**
 * Promotion QR codes: each holds a short link ({siteUrl}/q/{code}) that opens the chosen page, so the page can change
 * after printing. nowMs comes from the server so the status is the same on server and browser.
 */
export function PromoLinksManager({
  links,
  trades,
  siteUrl,
  nowMs,
}: {
  links: AdminPromoLink[];
  trades: PromoTrade[];
  siteUrl: string;
  nowMs: number;
}) {
  const t = useTranslations("promotions.admin");
  const [creating, setCreating] = useState(false);

  return (
    <div className="flex flex-col gap-4">
      {creating ? (
        <Card className="p-5 sm:p-6">
          <h2 className="mb-4 text-lg font-bold">{t("newTitle")}</h2>
          <PromoLinkForm trades={trades} onDone={() => setCreating(false)} />
        </Card>
      ) : (
        <div>
          <Button onClick={() => setCreating(true)}>
            <Plus className="size-4" aria-hidden="true" />
            {t("new")}
          </Button>
        </div>
      )}

      {links.length === 0 ? (
        <p className="text-muted-foreground">{t("empty")}</p>
      ) : (
        <ul className="flex flex-col gap-3">
          {links.map((link) => (
            <li key={link.id}>
              <PromoLinkRow link={link} status={statusOf(link, nowMs)} trades={trades} siteUrl={siteUrl} />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function PromoLinkRow({
  link,
  status,
  trades,
  siteUrl,
}: {
  link: AdminPromoLink;
  status: Status;
  trades: PromoTrade[];
  siteUrl: string;
}) {
  const t = useTranslations("promotions.admin");
  const format = useFormatter();
  const [panel, setPanel] = useState<Panel>(null);
  const toggle = (next: Panel) => setPanel((current) => (current === next ? null : next));
  const shortUrl = `${siteUrl.replace(/\/$/, "")}${SCAN_PATH}/${link.code}`;

  const actions: { key: Exclude<Panel, null>; icon: typeof QrCode; label: string }[] = [
    { key: "qr", icon: QrCode, label: t("showQr", { name: link.name }) },
    { key: "scans", icon: BarChart3, label: t("showScans", { name: link.name }) },
    { key: "edit", icon: Pencil, label: t("edit", { name: link.name }) },
  ];

  return (
    <Card className="flex flex-col gap-3 p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <span className="flex flex-wrap items-center gap-2 font-semibold">
            {link.name}
            <Badge variant={STATUS_BADGE[status]}>{t(`status.${status}`)}</Badge>
          </span>
          <span className="text-sm text-muted-foreground">
            <span className="font-mono font-semibold text-foreground">{link.code}</span> → {link.targetPath}
          </span>
          <span className="text-xs text-muted-foreground">
            {t("scans", { total: Number(link.totalScans), recent: Number(link.scansLast30Days) })}
            {link.lastScanOn &&
              ` · ${t("lastScan", { date: format.dateTime(new Date(`${link.lastScanOn}T00:00:00`), { dateStyle: "medium" }) })}`}
          </span>
        </div>
        <div className="flex gap-1">
          {actions.map(({ key, icon: Icon, label }) => (
            <Button
              key={key}
              variant="ghost"
              size="icon"
              aria-label={label}
              aria-expanded={panel === key}
              className={cn(panel === key && "bg-background")}
              onClick={() => toggle(key)}
            >
              <Icon className="size-4" aria-hidden="true" />
            </Button>
          ))}
        </div>
      </div>
      {panel && (
        <div className="border-t border-border pt-4">
          {panel === "qr" && <QrCodeCard url={shortUrl} code={link.code} />}
          {panel === "scans" && <ScansPanel id={link.id} />}
          {panel === "edit" && <PromoLinkForm link={link} trades={trades} onDone={() => setPanel(null)} />}
        </div>
      )}
    </Card>
  );
}

function ScansPanel({ id }: { id: string }) {
  const t = useTranslations("promotions.admin.chart");
  const [days, setDays] = useState<PromoLinkDay[] | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let active = true;
    browserApi
      .GET("/api/v1/admin/promo-links/{id}/scans", { params: { path: { id } } })
      .then(({ data }) => {
        if (!active) return;
        if (data) setDays(data);
        else setFailed(true);
      })
      .catch(() => active && setFailed(true));
    return () => {
      active = false;
    };
  }, [id]);

  if (failed) return <FormMessage tone="error">{t("loadFailed")}</FormMessage>;
  if (!days) {
    return (
      <p className="text-sm text-muted-foreground" role="status">
        {t("loading")}
      </p>
    );
  }
  return <ScansChart days={days} />;
}
