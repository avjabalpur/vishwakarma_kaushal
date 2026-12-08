import type { Metadata } from "next";
import { getNow, getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { getAdminRegions } from "@/features/admin/server";
import { AnnouncementsManager } from "@/features/announcements";
import { getAdminAnnouncements } from "@/features/announcements/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("announcements.admin"))("title") };
}

export default async function AdminAnnouncementsPage() {
  const t = await getTranslations("announcements.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Announcements />
      </Suspense>
    </>
  );
}

async function Announcements() {
  const [tCommon, announcements, regions] = await Promise.all([
    getTranslations("common"),
    getAdminAnnouncements(),
    getAdminRegions(),
  ]);
  const now = await getNow();
  if (!announcements) return <EmptyState title={tCommon("noPermission")} />;

  // Cities open somewhere, plus any city an announcement already uses.
  const used = new Set(announcements.map((a) => a.regionId).filter(Boolean));
  const cities = (regions ?? [])
    .filter((r) => r.kind === "city" && (r.operatingStatus !== "hidden" || used.has(r.id)))
    .map((r) => ({ id: r.id, nameEn: r.nameEn, nameHi: r.nameHi }));

  return <AnnouncementsManager announcements={announcements} cities={cities} nowMs={now.getTime()} />;
}
