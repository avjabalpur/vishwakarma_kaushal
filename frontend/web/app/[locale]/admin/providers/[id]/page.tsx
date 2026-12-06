import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { ProviderDetail } from "@/features/admin";

type Params = PageProps<"/[locale]/admin/providers/[id]">["params"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.provider"))("title") };
}

export default function AdminProviderPage({ params }: PageProps<"/[locale]/admin/providers/[id]">) {
  return (
    <Suspense fallback={<PanelPageSkeleton />}>
      <Provider params={params} />
    </Suspense>
  );
}

async function Provider({ params }: { params: Params }) {
  const { id } = await params;
  return <ProviderDetail id={id} />;
}
