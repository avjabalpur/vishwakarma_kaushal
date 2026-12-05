import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { UserDetail } from "@/features/admin";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.user"))("title") };
}

export default async function AdminUserPage({ params }: PageProps<"/[locale]/admin/users/[id]">) {
  const { id } = await params;
  return <UserDetail id={id} />;
}
