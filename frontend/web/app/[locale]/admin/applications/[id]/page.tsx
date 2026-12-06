import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { ApplicationReview } from "@/features/admin";

type Params = PageProps<"/[locale]/admin/applications/[id]">["params"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.applications"))("title") };
}

export default function AdminApplicationPage({ params }: PageProps<"/[locale]/admin/applications/[id]">) {
  return (
    <Suspense fallback={<PanelPageSkeleton />}>
      <Review params={params} />
    </Suspense>
  );
}

async function Review({ params }: { params: Params }) {
  const { id } = await params;
  return <ApplicationReview id={id} />;
}
