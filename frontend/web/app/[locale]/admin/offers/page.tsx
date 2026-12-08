import type { Metadata } from "next";
import { getNow, getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { getAdminRegions } from "@/features/admin/server";
import { getCategories } from "@/features/catalog/server";
import { OffersManager, type OfferChoice } from "@/features/referrals";
import { getAdminOffers } from "@/features/referrals/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("referrals.admin.offers"))("title") };
}

export default async function AdminOffersPage() {
  const t = await getTranslations("referrals.admin.offers");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Offers />
      </Suspense>
    </>
  );
}

async function Offers() {
  const [tCommon, offers, categories, regions] = await Promise.all([
    getTranslations("common"),
    getAdminOffers(),
    getCategories(),
    getAdminRegions(),
  ]);
  if (!offers || !regions) return <EmptyState title={tCommon("noPermission")} />;
  const now = await getNow(); // after the request-time data, so the page is not prerendered with a fixed time

  // Trades first (whole trade), then each trade's services grouped under it.
  const trades = categories.filter((c) => !c.parentId);
  const choices: OfferChoice[] = trades.flatMap((trade) => [
    { id: trade.id, nameEn: trade.nameEn, nameHi: trade.nameHi, group: trade.nameEn },
    ...categories
      .filter((c) => c.parentId === trade.id)
      .map((c) => ({ id: c.id, nameEn: `— ${c.nameEn}`, nameHi: `— ${c.nameHi}`, group: trade.nameEn })),
  ]);
  const cities: OfferChoice[] = regions
    .filter((r) => r.kind === "city" && r.operatingStatus !== "hidden")
    .map((r) => ({ id: r.id, nameEn: r.nameEn, nameHi: r.nameHi }))
    .sort((a, b) => a.nameEn.localeCompare(b.nameEn));

  return <OffersManager offers={offers} categories={choices} cities={cities} nowMs={now.getTime()} />;
}
