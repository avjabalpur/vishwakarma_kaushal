import { getTranslations } from "next-intl/server";

const pulse = "animate-pulse motion-reduce:animate-none";

/**
 * Placeholder for the data part of a panel page. Pages wrap their data in <Suspense> with this
 * fallback so client navigations (including page/filter changes) show the page at once.
 */
export async function PanelContentSkeleton() {
  const t = await getTranslations("common");
  return (
    <div role="status" className={`h-40 rounded-(--radius-card) bg-border/60 ${pulse}`}>
      <span className="sr-only">{t("loading")}</span>
    </div>
  );
}

/** Placeholder for a whole panel page (title row + content), used when the title itself needs data. */
export async function PanelPageSkeleton() {
  const t = await getTranslations("common");
  return (
    <div role="status" className="flex flex-col gap-6">
      <span className="sr-only">{t("loading")}</span>
      <div className="flex flex-col gap-2" aria-hidden="true">
        <div className={`h-8 w-56 max-w-full rounded-lg bg-border/70 ${pulse}`} />
        <div className={`h-5 w-80 max-w-full rounded-lg bg-border/50 ${pulse}`} />
      </div>
      <div className={`h-40 rounded-(--radius-card) bg-border/60 ${pulse}`} aria-hidden="true" />
    </div>
  );
}
