import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { UserDetail } from "@/features/admin";

type Params = PageProps<"/[locale]/admin/users/[id]">["params"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.user"))("title") };
}

export default function AdminUserPage({ params }: PageProps<"/[locale]/admin/users/[id]">) {
  return (
    <Suspense fallback={<PanelPageSkeleton />}>
      <User params={params} />
    </Suspense>
  );
}

async function User({ params }: { params: Params }) {
  const { id } = await params;
  return <UserDetail id={id} />;
}
