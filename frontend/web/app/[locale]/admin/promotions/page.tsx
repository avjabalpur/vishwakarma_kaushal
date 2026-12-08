import type { Metadata } from "next";
import { getLocale, getNow, getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { publicEnv } from "@/config/env";
import { localizedName } from "@/features/catalog";
import { getCategories } from "@/features/catalog/server";
import { PromoLinksManager } from "@/features/promotions";
import { getAdminPromoLinks } from "@/features/promotions/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("promotions.admin"))("title") };
}

export default async function AdminPromotionsPage() {
  const t = await getTranslations("promotions.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Promotions />
      </Suspense>
    </>
  );
}

async function Promotions() {
  const [tCommon, links, categories, locale] = await Promise.all([
    getTranslations("common"),
    getAdminPromoLinks(),
    getCategories(),
    getLocale(),
  ]);
  if (!links) return <EmptyState title={tCommon("noPermission")} />;
  const now = await getNow();

  const trades = categories
    .filter((c) => !c.parentId)
    .map((c) => ({ slug: c.slug, name: localizedName(c, locale) }));

  return (
    <PromoLinksManager
      links={links}
      trades={trades}
      siteUrl={publicEnv.NEXT_PUBLIC_SITE_URL}
      nowMs={now.getTime()}
    />
  );
}
