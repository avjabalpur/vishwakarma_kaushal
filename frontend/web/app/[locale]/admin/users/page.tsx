import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/shared/page-header";
import { UsersList } from "@/features/admin";
import { readSearchParam } from "@/features/search";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.users"))("title") };
}

export default async function AdminUsersPage({ searchParams }: PageProps<"/[locale]/admin/users">) {
  const [t, params] = await Promise.all([getTranslations("admin.users"), searchParams]);
  const page = Number(readSearchParam(params.page)) || undefined;

  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <UsersList
        filters={{
          search: readSearchParam(params.search),
          role: readSearchParam(params.role),
          status: readSearchParam(params.status),
          page,
        }}
      />
    </>
  );
}
