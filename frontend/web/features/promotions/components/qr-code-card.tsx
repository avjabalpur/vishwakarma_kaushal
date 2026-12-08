"use client";

import { Check, Copy, Download } from "lucide-react";
import QRCode from "qrcode";
import { useTranslations } from "next-intl";
import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";

/** A design token's colour as hex (QR images need real colours); falls back when the token cannot be read. */
function tokenColor(name: string, fallback: string): string {
  const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
  return /^#[0-9a-f]{6}$/i.test(value) ? value : fallback;
}

/** High error correction, so the code still scans when printed small, creased or partly covered. */
function qrOptions() {
  return {
    errorCorrectionLevel: "H" as const,
    margin: 2,
    color: {
      dark: tokenColor("--color-navy-900", "#000000"),
      light: tokenColor("--color-surface", "#ffffff"),
    },
  };
}

function downloadFile(href: string, fileName: string) {
  const link = document.createElement("a");
  link.href = href;
  link.download = fileName;
  link.click();
}

/**
 * The QR image for a short link, made in the browser (no outside QR service sees our links), with PNG download for
 * print, SVG for designers, and the short link to copy.
 */
export function QrCodeCard({ url, code }: { url: string; code: string }) {
  const t = useTranslations("promotions.admin.qr");
  const [preview, setPreview] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    let active = true;
    QRCode.toDataURL(url, { ...qrOptions(), width: 320 })
      .then((dataUrl) => active && setPreview(dataUrl))
      .catch(() => active && setPreview(null));
    return () => {
      active = false;
    };
  }, [url]);

  const downloadPng = async () =>
    downloadFile(await QRCode.toDataURL(url, { ...qrOptions(), width: 1200 }), `vk-qr-${code}.png`);

  const downloadSvg = async () => {
    const svg = await QRCode.toString(url, { ...qrOptions(), type: "svg" });
    const href = URL.createObjectURL(new Blob([svg], { type: "image/svg+xml" }));
    downloadFile(href, `vk-qr-${code}.svg`);
    URL.revokeObjectURL(href);
  };

  const copy = async () => {
    await navigator.clipboard.writeText(url);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  return (
    <div className="flex flex-col items-center gap-3 sm:flex-row sm:items-start">
      <div className="size-40 shrink-0 rounded-lg border border-border bg-surface p-1">
        {preview && (
          // eslint-disable-next-line @next/next/no-img-element -- a generated data URL; next/image adds nothing here
          <img src={preview} alt={t("alt", { url })} className="size-full" />
        )}
      </div>
      <div className="flex min-w-0 flex-col gap-2">
        <p className="text-sm text-muted-foreground">{t("help")}</p>
        <p className="font-mono text-sm font-semibold break-all">{url}</p>
        <div className="flex flex-wrap gap-2">
          <Button size="sm" onClick={() => void downloadPng()}>
            <Download className="size-4" aria-hidden="true" />
            {t("png")}
          </Button>
          <Button size="sm" variant="outline" onClick={() => void downloadSvg()}>
            <Download className="size-4" aria-hidden="true" />
            {t("svg")}
          </Button>
          <Button size="sm" variant="ghost" onClick={() => void copy()}>
            {copied ? (
              <Check className="size-4" aria-hidden="true" />
            ) : (
              <Copy className="size-4" aria-hidden="true" />
            )}
            {copied ? t("copied") : t("copy")}
          </Button>
        </div>
      </div>
    </div>
  );
}
