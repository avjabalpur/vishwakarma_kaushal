import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ReferralRulesEditor } from "@/features/referrals";
import { getReferralRules, ReferralsList } from "@/features/referrals/server";
import { readSearchParam } from "@/features/search";

type SearchParams = PageProps<"/[locale]/admin/referrals">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("referrals.admin"))("title") };
}

export default async function AdminReferralsPage({ searchParams }: PageProps<"/[locale]/admin/referrals">) {
  const t = await getTranslations("referrals.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <section aria-labelledby="referral-rules" className="flex flex-col gap-3">
        <h2 id="referral-rules" className="text-lg font-bold">
          {t("rules.title")}
        </h2>
        <p className="text-sm text-muted-foreground">{t("rules.description")}</p>
        <Suspense fallback={<PanelContentSkeleton />}>
          <Rules />
        </Suspense>
      </section>
      <section aria-labelledby="referral-list" className="mt-10 flex flex-col gap-3">
        <h2 id="referral-list" className="text-lg font-bold">
          {t("list.title")}
        </h2>
        <Suspense fallback={<PanelContentSkeleton />}>
          <Referrals searchParams={searchParams} />
        </Suspense>
      </section>
    </>
  );
}

async function Rules() {
  const [rules, tCommon] = await Promise.all([getReferralRules(), getTranslations("common")]);
  return rules ? <ReferralRulesEditor rules={rules} /> : <EmptyState title={tCommon("noPermission")} />;
}

async function Referrals({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <ReferralsList
      filters={{
        status: readSearchParam(params.status),
        search: readSearchParam(params.search),
        page: Number(readSearchParam(params.page)) || undefined,
      }}
    />
  );
}
